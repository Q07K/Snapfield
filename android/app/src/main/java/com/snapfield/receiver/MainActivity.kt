package com.snapfield.receiver

import android.animation.ObjectAnimator
import android.animation.ValueAnimator
import android.app.Activity
import android.content.ClipData
import android.content.ClipboardManager
import android.content.Intent
import android.content.pm.PackageManager
import android.content.res.ColorStateList
import android.os.Build
import android.os.Bundle
import android.provider.Settings
import android.view.Gravity
import android.view.View
import android.widget.Button
import android.widget.FrameLayout
import android.widget.ImageView
import android.widget.LinearLayout
import android.widget.TextView
import android.widget.Toast
import com.snapfield.receiver.input.KeyboardSwitch
import com.snapfield.receiver.input.SnapfieldAccessibilityService
import com.snapfield.receiver.ui.Palette
import com.snapfield.receiver.ui.bigButton
import com.snapfield.receiver.ui.card
import com.snapfield.receiver.ui.dp
import com.snapfield.receiver.ui.header
import com.snapfield.receiver.ui.icon
import com.snapfield.receiver.ui.iconButton
import com.snapfield.receiver.ui.iconTile
import com.snapfield.receiver.ui.openAccessibilitySettings
import com.snapfield.receiver.ui.paintTile
import com.snapfield.receiver.ui.rounded
import com.snapfield.receiver.ui.setIcon
import com.snapfield.receiver.ui.setScreen
import com.snapfield.receiver.ui.showA11yDisclosure
import com.snapfield.receiver.ui.showKeyboardSheet
import com.snapfield.receiver.ui.showRegenerateSheet
import com.snapfield.receiver.ui.smallButton
import com.snapfield.receiver.ui.text
import com.snapfield.receiver.ui.withStartMargin
import com.snapfield.receiver.ui.withTopMargin
import java.net.NetworkInterface

/**
 * Receiver main panel: getting connected. Top-down: a status hero (waiting
 * pulse / connected / being-driven glow), a setup checklist that walks the four
 * gates in order and disappears once done, the pairing-code card with
 * copy/hide/regenerate, and start/stop. How the device behaves while driven
 * (cursor size, keyboard, keep-awake) lives in [SettingsActivity].
 */
class MainActivity : Activity() {

    companion object {
        /** Opened from the "PC 키 입력을 받으려면" notice. */
        const val EXTRA_PICK_KEYBOARD = "pickKeyboard"
    }

    // Opened from the keyboard notice: show the keyboard sheet once the window
    // has focus (the system picker it may lead to needs that).
    private var pickKeyboardPending = false

    private lateinit var hero: LinearLayout
    private lateinit var heroIcon: FrameLayout
    private lateinit var heroTitle: TextView
    private lateinit var heroSub: TextView
    private var heroPulse: ObjectAnimator? = null

    private lateinit var checklist: LinearLayout
    private class Step(val iconRes: Int, val tile: FrameLayout, val label: TextView, val go: ImageView)
    private val stepViews = mutableListOf<Step>()

    private lateinit var codeText: TextView
    private lateinit var hideButton: Button
    private lateinit var ipText: TextView
    private var codeHidden = false

    private lateinit var startButton: Button
    private lateinit var status: TextView

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)

        if (Build.VERSION.SDK_INT >= 33 &&
            checkSelfPermission(android.Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED)
            requestPermissions(arrayOf(android.Manifest.permission.POST_NOTIFICATIONS), 1)

        val root = LinearLayout(this)
        root.addView(header("Snapfield", trailing = iconButton(R.drawable.ic_settings, "설정") {
            startActivity(Intent(this, SettingsActivity::class.java))
        }))

        // ── hero: what state am I in, at a glance ────────────────────────────
        heroIcon = iconTile(R.drawable.ic_power, Palette.SUB, Palette.BUTTON, 44, 22, oval = true)
        heroTitle = text("", 17f, Palette.TEXT, bold = true)
        heroSub = text("", 13.5f, Palette.SUB)
        hero = LinearLayout(this).apply {
            orientation = LinearLayout.HORIZONTAL
            gravity = Gravity.CENTER_VERTICAL
            setPadding(dp(16), dp(16), dp(16), dp(16))
            addView(heroIcon)
            addView(LinearLayout(this@MainActivity).apply {
                orientation = LinearLayout.VERTICAL
                addView(heroTitle)
                addView(heroSub)
            }, LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f).apply { marginStart = dp(14) })
        }
        root.addView(hero.withTopMargin(dp(14)))

        // ── setup checklist: the four gates, in order, until they're done ────
        checklist = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setPadding(0, dp(4), 0, dp(4))
            background = rounded(Palette.CARD, dp(14), Palette.CARD_STROKE, dp(1))
        }
        addStep("수신 시작", R.drawable.ic_play) { toggleReceiver(startOnly = true) }
        addStep("접근성 권한 켜기 (커서·탭)", R.drawable.ic_accessibility) { openAccessibilitySettings() }
        addStep("Snapfield 키보드 켜기", R.drawable.ic_keyboard) {
            startActivity(Intent(Settings.ACTION_INPUT_METHOD_SETTINGS))
        }
        if (KeyboardSwitch.supported) addStep("키보드 자동 전환 켜기", R.drawable.ic_swap) { enableAutoKeyboard() }
        else addStep("입력할 때 키보드 전환", R.drawable.ic_swap) { showKeyboardSheet { refresh(ReceiverService.statusText) } }
        root.addView(checklist.withTopMargin(dp(12)))

        // ── pairing code card ─────────────────────────────────────────────────
        val codeCard = card()
        codeCard.addView(text("연결 코드 (PC에서 입력)", 13f, Palette.SUB))
        codeText = text("", 34f, Palette.GOOD, bold = true, mono = true).apply { letterSpacing = 0.2f }
        codeCard.addView(codeText.withTopMargin(dp(2)))
        val actions = LinearLayout(this).apply { orientation = LinearLayout.HORIZONTAL }
        actions.addView(smallButton("복사", R.drawable.ic_copy) { copyPin() })
        hideButton = smallButton("가리기", R.drawable.ic_eye_off) {
            codeHidden = !codeHidden; refresh(ReceiverService.statusText)
        }
        actions.addView(hideButton.withStartMargin(dp(8)))
        actions.addView(smallButton("재발급", R.drawable.ic_refresh) {
            showRegenerateSheet { refresh(ReceiverService.statusText) }
        }.withStartMargin(dp(8)))
        codeCard.addView(actions.withTopMargin(dp(8)))
        codeCard.addView(text("이 기기의 IP", 13f, Palette.SUB).withTopMargin(dp(14)))
        ipText = text("", 15f, Palette.TEXT, bold = true, mono = true)
        codeCard.addView(ipText)
        root.addView(codeCard.withTopMargin(dp(12)))

        // ── start / stop ──────────────────────────────────────────────────────
        startButton = bigButton("", Palette.ACCENT, 0xFFFFFFFF, heightDp = 52) { toggleReceiver() }
            .apply { textSize = 16f }
        root.addView(startButton.withTopMargin(dp(14)))

        status = text("", 12.5f, Palette.FAINT)
        root.addView(status.withTopMargin(dp(10)))

        setScreen(root)
        // targetSdk 36: Android 16 no longer calls onBackPressed() (predictive
        // back), so back finished the panel. Keep "back = to the background"
        // there too; older versions still go through onBackPressed below.
        if (Build.VERSION.SDK_INT >= 33)
            onBackInvokedDispatcher.registerOnBackInvokedCallback(
                android.window.OnBackInvokedDispatcher.PRIORITY_DEFAULT
            ) { moveTaskToBack(true) }
        ReceiverService.listener = { s -> runOnUiThread { refresh(s) } }
        pickKeyboardPending = intent?.getBooleanExtra(EXTRA_PICK_KEYBOARD, false) == true
    }

    override fun onNewIntent(intent: Intent) {
        super.onNewIntent(intent)
        if (intent.getBooleanExtra(EXTRA_PICK_KEYBOARD, false)) {
            pickKeyboardPending = true
            if (hasWindowFocus()) pickKeyboard()
        }
    }

    private fun pickKeyboard() {
        pickKeyboardPending = false
        showKeyboardSheet { refresh(ReceiverService.statusText) }
    }

    override fun onResume() {
        super.onResume()
        refresh(ReceiverService.statusText)
    }

    override fun onWindowFocusChanged(hasFocus: Boolean) {
        super.onWindowFocusChanged(hasFocus)
        if (hasFocus) {
            ReceiverService.instance?.trySyncClipboard()
            refresh(ReceiverService.statusText)
            if (pickKeyboardPending) pickKeyboard()
        }
    }

    override fun onDestroy() {
        ReceiverService.listener = null
        super.onDestroy()
    }

    // ── state → pixels ─────────────────────────────────────────────────────────
    private fun refresh(statusText: String) {
        // Hero.
        val kind = ReceiverService.stateKind
        val name = ReceiverService.controllerName ?: "조작 기기"
        hero.background = if (kind == "live") rounded(0xFF10162B, dp(14), Palette.ACCENT, dp(2))
            else rounded(Palette.CARD, dp(14), Palette.CARD_STROKE, dp(1))
        when (kind) {
            "live" -> heroIcon.paintTile(R.drawable.ic_cursor, Palette.ACCENT_SOFT, Palette.ACCENT_BG)
            "connected" -> heroIcon.paintTile(R.drawable.ic_link, Palette.GOOD, Palette.GOOD_BG)
            "waiting" -> heroIcon.paintTile(R.drawable.ic_wifi, Palette.WARN, Palette.WARN_BG)
            else -> heroIcon.paintTile(R.drawable.ic_power, Palette.SUB, Palette.BUTTON)
        }
        heroTitle.text = when (kind) {
            "live" -> "${name}이(가) 조작 중"
            "connected" -> "${name}에 연결됨"
            "waiting" -> "연결 대기 중…"
            else -> "수신 꺼짐"
        }
        heroSub.text = when (kind) {
            "live" -> if (SnapfieldAccessibilityService.isEnabled) "커서가 이 화면에 있습니다"
                      else "접근성 권한이 꺼져 있어 커서가 보이지 않습니다. 아래 2단계를 켜 주세요"
            "connected" -> "PC에서 커서를 밀어 넘어오세요"
            "waiting" -> "PC의 '기기 추가' 목록에 이 기기가 표시됩니다"
            else -> "아래에서 수신을 시작하세요"
        }
        heroPulse?.cancel(); heroPulse = null
        heroIcon.alpha = 1f
        if (kind == "waiting") {
            heroPulse = ObjectAnimator.ofFloat(heroIcon, "alpha", 0.35f, 1f).apply {
                duration = 900; repeatMode = ValueAnimator.REVERSE; repeatCount = ValueAnimator.INFINITE; start()
            }
        }

        // Checklist: highlight the first undone step; hide once 1–3 are done
        // (step 4 is situational — it matters when you actually type).
        val done = listOf(
            ReceiverService.running,
            SnapfieldAccessibilityService.isEnabled,
            KeyboardSwitch.isEnabled(this),
            if (KeyboardSwitch.supported) Prefs.autoKeyboard(this) && Prefs.a11yConsentCurrent(this)
            else KeyboardSwitch.isSelected(this),
        )
        val setupDone = done[0] && done[1] && done[2]
        checklist.visibility = if (setupDone) View.GONE else View.VISIBLE
        if (!setupDone) {
            val current = done.indexOfFirst { !it }
            stepViews.forEachIndexed { i, step ->
                val isDone = done[i]
                when {
                    isDone -> step.tile.paintTile(R.drawable.ic_check, Palette.GOOD, Palette.GOOD_BG)
                    i == current -> step.tile.paintTile(step.iconRes, Palette.ACCENT_SOFT, Palette.ACCENT_BG)
                    else -> step.tile.paintTile(step.iconRes, Palette.SUB, Palette.BUTTON)
                }
                step.label.setTextColor((if (isDone) Palette.SUB else Palette.TEXT).toInt())
                // A finished step has nothing left to open.
                step.go.visibility = if (isDone) View.INVISIBLE else View.VISIBLE
                step.go.imageTintList = ColorStateList.valueOf(
                    (if (i == current) Palette.ACCENT_SOFT else Palette.FAINT).toInt())
            }
        }

        // Code, start/stop, status line.
        val pin = Prefs.pin(this)
        codeText.text = if (codeHidden) "••••••" else pin
        hideButton.text = if (codeHidden) "보이기" else "가리기"
        hideButton.setIcon(if (codeHidden) R.drawable.ic_eye else R.drawable.ic_eye_off, 16)
        ipText.text = localIps() // Wi-Fi can change while the app is open
        val running = ReceiverService.running
        startButton.text = if (running) "수신 중지" else "수신 시작 (연결 대기)"
        startButton.setTextColor((if (running) Palette.TEXT else 0xFFFFFFFF).toInt())
        startButton.background = if (running) rounded(Palette.BUTTON, dp(12), Palette.BUTTON_STROKE, dp(1))
            else rounded(Palette.ACCENT, dp(12))
        startButton.setIcon(if (running) R.drawable.ic_stop else R.drawable.ic_play)
        status.text = statusText
    }

    // ── actions ───────────────────────────────────────────────────────────────
    private fun toggleReceiver(startOnly: Boolean = false) {
        if (ReceiverService.running) { if (!startOnly) ReceiverService.stop(this) }
        else ReceiverService.start(this)
        startButton.postDelayed({ refresh(ReceiverService.statusText) }, 300L)
    }

    /** Step 4 on Android 11+: let the app switch keyboards for the PC. */
    private fun enableAutoKeyboard() {
        val on = {
            Prefs.setAutoKeyboard(this, true)
            Toast.makeText(this, "PC 커서가 오면 키보드를 자동으로 바꿉니다", Toast.LENGTH_SHORT).show()
            refresh(ReceiverService.statusText)
        }
        if (Prefs.a11yConsentCurrent(this)) on() else showA11yDisclosure(onAgree = on)
    }

    private fun copyPin() {
        val cm = getSystemService(CLIPBOARD_SERVICE) as ClipboardManager
        cm.setPrimaryClip(ClipData.newPlainText("Snapfield", Prefs.pin(this)))
        Toast.makeText(this, "연결 코드 복사됨", Toast.LENGTH_SHORT).show()
    }

    private fun addStep(labelText: String, iconRes: Int, onTap: () -> Unit) {
        val tile = iconTile(iconRes, Palette.SUB, Palette.BUTTON)
        // Larger than the rest of the panel: the steps are what a first-time
        // user has to read, often with the phone propped up at a distance.
        val label = text(labelText, 15f, Palette.TEXT)
        val go = icon(R.drawable.ic_chevron_right, Palette.ACCENT_SOFT, 18)
        val row = LinearLayout(this).apply {
            orientation = LinearLayout.HORIZONTAL
            gravity = Gravity.CENTER_VERTICAL
            minimumHeight = dp(52)
            setPadding(dp(14), dp(6), dp(14), dp(6))
            addView(tile)
            addView(label, LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f).apply { marginStart = dp(12) })
            addView(go)
            setOnClickListener { onTap() }
        }
        checklist.addView(row)
        stepViews.add(Step(iconRes, tile, label, go))
    }

    private fun localIps(): String = try {
        NetworkInterface.getNetworkInterfaces().asSequence()
            .filter { it.isUp && !it.isLoopback }
            .flatMap { it.inetAddresses.asSequence() }
            .filterIsInstance<java.net.Inet4Address>()
            .map { it.hostAddress ?: "" }
            .filter { it.isNotEmpty() && !it.startsWith("169.254.") }
            .distinct()
            .joinToString("   ")
            .ifEmpty { "IP를 찾지 못했습니다 (Wi-Fi 확인)" }
    } catch (_: Exception) { "IP를 찾지 못했습니다" }

    @Deprecated("Deprecated in Java")
    override fun onBackPressed() {
        // Leave the receiver running in the background, like the desktop tray.
        moveTaskToBack(true)
    }
}
