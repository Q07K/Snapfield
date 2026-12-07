package com.snapfield.receiver

import android.animation.ObjectAnimator
import android.animation.ValueAnimator
import android.app.Activity
import android.app.AlertDialog
import android.content.ClipData
import android.content.ClipboardManager
import android.content.Intent
import android.content.pm.PackageManager
import android.graphics.Typeface
import android.graphics.drawable.GradientDrawable
import android.os.Build
import android.os.Bundle
import android.provider.Settings
import android.util.TypedValue
import android.view.Gravity
import android.view.View
import android.view.WindowInsets
import android.view.inputmethod.InputMethodManager
import android.widget.Button
import android.widget.LinearLayout
import android.widget.Switch
import android.widget.TextView
import android.widget.Toast
import com.snapfield.receiver.input.SnapfieldAccessibilityService
import java.net.NetworkInterface

/**
 * Receiver control panel. Top-down: a status hero (waiting pulse / connected /
 * being-driven glow), a setup checklist that walks the four gates in order and
 * disappears once done, the pairing-code card with copy/hide/regenerate, the
 * keep-awake switches, and start/stop.
 */
class MainActivity : Activity() {

    private lateinit var hero: LinearLayout
    private lateinit var heroDot: View
    private lateinit var heroTitle: TextView
    private lateinit var heroSub: TextView
    private var heroPulse: ObjectAnimator? = null

    private lateinit var checklist: LinearLayout
    private class Step(val num: TextView, val label: TextView, val go: TextView, val row: LinearLayout)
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

        val root = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setBackgroundColor(0xFF0A0A11.toInt())
            setPadding(dp(22), dp(40), dp(22), dp(22))
        }

        root.addView(text("Snapfield", 22f, 0xFFEAECF6, bold = true))

        // ── hero: what state am I in, at a glance ────────────────────────────
        heroDot = View(this)
        heroTitle = text("", 15f, 0xFFEAECF6, bold = true).apply { gravity = Gravity.CENTER }
        heroSub = text("", 10.5f, 0xFF9A9EAD).apply { gravity = Gravity.CENTER }
        hero = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            gravity = Gravity.CENTER
            setPadding(dp(14), dp(16), dp(14), dp(16))
            addView(heroDot, LinearLayout.LayoutParams(dp(12), dp(12)).apply {
                gravity = Gravity.CENTER_HORIZONTAL; bottomMargin = dp(8)
            })
            addView(heroTitle)
            addView(heroSub)
        }
        root.addView(hero.withTopMargin(dp(14)))

        // ── setup checklist: the four gates, in order, until they're done ────
        checklist = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL }
        addStep("수신 시작") { toggleReceiver(startOnly = true) }
        addStep("접근성 권한 켜기 (커서·탭)") { openAccessibilitySettings() }
        addStep("Snapfield 키보드 켜기") { startActivity(Intent(Settings.ACTION_INPUT_METHOD_SETTINGS)) }
        addStep("입력할 때 키보드 전환") {
            (getSystemService(INPUT_METHOD_SERVICE) as InputMethodManager).showInputMethodPicker()
        }
        root.addView(checklist.withTopMargin(dp(12)))

        // ── pairing code card ─────────────────────────────────────────────────
        val codeCard = card()
        codeCard.addView(text("연결 코드 (PC에서 입력)", 10f, 0xFF9A9EAD))
        codeText = text("", 26f, 0xFF5FCF8A, bold = true, mono = true)
        codeCard.addView(codeText)
        val actions = LinearLayout(this).apply { orientation = LinearLayout.HORIZONTAL }
        actions.addView(smallButton("복사") { copyPin() })
        hideButton = smallButton("가리기") { codeHidden = !codeHidden; refresh(ReceiverService.statusText) }
        actions.addView(hideButton.withStartMargin(dp(6)))
        actions.addView(smallButton("재발급…") { confirmRegeneratePin() }.withStartMargin(dp(6)))
        codeCard.addView(actions.withTopMargin(dp(8)))
        codeCard.addView(text("이 기기의 IP", 10f, 0xFF9A9EAD).withTopMargin(dp(12)))
        ipText = text("", 13f, 0xFFEBB257, bold = true, mono = true)
        codeCard.addView(ipText)
        root.addView(codeCard.withTopMargin(dp(12)))

        // ── keep-awake: a sleeping screen can't take gestures ────────────────
        val awakeCard = card()
        awakeCard.addView(switchRow(
            "조작 중 화면 유지", "PC 커서가 있는 동안 화면이 꺼지지 않음",
            Prefs.keepAwakeControlled(this),
        ) { on -> Prefs.setKeepAwakeControlled(this, on); ReceiverService.instance?.refreshKeepAwake() })
        awakeCard.addView(divider().withTopMargin(dp(9)))
        awakeCard.addView(switchRow(
            "수신 중 항상 화면 유지", "대기 중에도 유지 — 배터리 소모 큼",
            Prefs.keepAwakeAlways(this),
        ) { on -> Prefs.setKeepAwakeAlways(this, on); ReceiverService.instance?.refreshKeepAwake() }.withTopMargin(dp(9)))
        root.addView(awakeCard.withTopMargin(dp(12)))

        startButton = Button(this).apply {
            isAllCaps = false
            stateListAnimator = null
            setTextSize(TypedValue.COMPLEX_UNIT_SP, 14f)
            typeface = Typeface.DEFAULT_BOLD
            setPadding(dp(16), dp(13), dp(16), dp(13))
            setOnClickListener { toggleReceiver() }
        }
        root.addView(startButton.withTopMargin(dp(14)))

        status = text("", 10.5f, 0xFF5B6070)
        root.addView(status.withTopMargin(dp(10)))

        // fillViewport + background: when the content is shorter than the screen
        // (receiving hides the setup steps) the window's gray default showed below it.
        val scroll = android.widget.ScrollView(this).apply {
            isFillViewport = true
            setBackgroundColor(0xFF0A0A11.toInt())
            addView(root)
        }
        // targetSdk 35+ draws under the status and navigation bars on Android 15+
        // (edge-to-edge, no opt-out at 36); older versions keep fitting the
        // window to the bars as before. Pad by the bars there, keeping the old
        // spacing below them. The top inset
        // pads the ScrollView itself (clipped), so scrolled content stops under
        // the status bar instead of running over the clock; the bottom one pads
        // the content, which may scroll behind the gesture bar as usual.
        if (Build.VERSION.SDK_INT >= 35) {
            scroll.clipToPadding = true
            scroll.setOnApplyWindowInsetsListener { v, insets ->
                val bars = insets.getInsets(WindowInsets.Type.systemBars() or WindowInsets.Type.displayCutout())
                v.setPadding(bars.left, bars.top, bars.right, 0)
                root.setPadding(dp(22), dp(40), dp(22), dp(22) + bars.bottom)
                insets
            }
        }
        setContentView(scroll)
        // targetSdk 36: Android 16 no longer calls onBackPressed() (predictive
        // back), so back finished the panel. Keep "back = to the background"
        // there too; older versions still go through onBackPressed below.
        if (Build.VERSION.SDK_INT >= 33)
            onBackInvokedDispatcher.registerOnBackInvokedCallback(
                android.window.OnBackInvokedDispatcher.PRIORITY_DEFAULT
            ) { moveTaskToBack(true) }
        ReceiverService.listener = { s -> runOnUiThread { refresh(s) } }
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
        val (bg, stroke) = when (kind) {
            "live" -> 0xFF10162B to 0xFF5B87EE
            "connected" -> 0xFF12201A to 0xFF274434
            "waiting" -> 0xFF12201A to 0xFF274434
            else -> 0xFF13131C to 0xFF262838
        }
        hero.background = GradientDrawable().apply {
            setColor(bg.toInt()); cornerRadius = dp(14).toFloat(); setStroke(dp(kind.let { if (it == "live") 2 else 1 }), stroke.toInt())
        }
        heroDot.background = GradientDrawable().apply {
            shape = GradientDrawable.OVAL
            setColor(when (kind) { "live" -> 0xFF5B87EE; "off" -> 0xFF3A3D50; else -> 0xFF5FCF8A }.toInt())
        }
        heroTitle.text = when (kind) {
            "live" -> "${name}이(가) 조작 중"
            "connected" -> "${name}에 연결됨"
            "waiting" -> "연결 대기 중…"
            else -> "수신 꺼짐"
        }
        heroSub.text = when (kind) {
            "live" -> "커서가 이 화면에 있습니다"
            "connected" -> "PC에서 커서를 밀어 넘어오세요"
            "waiting" -> "PC의 '기기 추가' 목록에 이 기기가 표시됩니다"
            else -> "아래에서 수신을 시작하세요"
        }
        heroPulse?.cancel(); heroPulse = null
        heroDot.alpha = 1f
        if (kind == "waiting") {
            heroPulse = ObjectAnimator.ofFloat(heroDot, "alpha", 0.25f, 1f).apply {
                duration = 900; repeatMode = ValueAnimator.REVERSE; repeatCount = ValueAnimator.INFINITE; start()
            }
        }

        // Checklist: highlight the first undone step; hide once 1–3 are done
        // (step 4 is situational — switch when you actually type).
        val done = listOf(
            ReceiverService.running,
            SnapfieldAccessibilityService.isEnabled,
            isImeEnabled(),
            isImeSelected(),
        )
        val setupDone = done[0] && done[1] && done[2]
        checklist.visibility = if (setupDone) View.GONE else View.VISIBLE
        if (!setupDone) {
            val current = done.indexOfFirst { !it }
            stepViews.forEachIndexed { i, step ->
                val isDone = done[i]
                step.num.text = if (isDone) "✓" else "${i + 1}"
                step.num.background = GradientDrawable().apply {
                    shape = GradientDrawable.OVAL
                    setColor(when { isDone -> 0xFF1D3527; i == current -> 0xFF5B87EE; else -> 0xFF1B1C26 }.toInt())
                }
                step.num.setTextColor((if (isDone) 0xFF5FCF8A else if (i == current) 0xFFFFFFFF else 0xFF5B6070).toInt())
                step.label.setTextColor((if (isDone) 0xFF6E7286 else 0xFFEAECF6).toInt())
                // A finished step has nothing left to open.
                step.go.visibility = if (isDone) View.INVISIBLE else View.VISIBLE
                step.go.setTextColor((if (i == current) 0xFF5B87EE else 0xFF6E7286).toInt())
                step.row.alpha = if (isDone) 0.6f else 1f
                step.row.background = GradientDrawable().apply {
                    setColor(0xFF161620.toInt()); cornerRadius = dp(10).toFloat()
                    setStroke(dp(1), (if (i == current) 0xFF2A3A66 else 0xFF262838).toInt())
                }
            }
        }

        // Code, start/stop, status line.
        val pin = Prefs.pin(this)
        codeText.text = if (codeHidden) "• • • • • •" else pin.chunked(1).joinToString(" ")
        hideButton.text = if (codeHidden) "보이기" else "가리기"
        ipText.text = localIps() // Wi-Fi can change while the app is open
        val running = ReceiverService.running
        startButton.text = if (running) "수신 중지" else "수신 시작 (연결 대기)"
        startButton.setTextColor((if (running) 0xFFE46D6D else 0xFFFFFFFF).toInt())
        startButton.background = GradientDrawable().apply {
            cornerRadius = dp(12).toFloat()
            if (running) { setColor(0xFF161620.toInt()); setStroke(dp(1), 0xFF3A2A30.toInt()) }
            else setColor(0xFF5B87EE.toInt())
        }
        status.text = statusText
    }

    // ── actions ───────────────────────────────────────────────────────────────
    private fun toggleReceiver(startOnly: Boolean = false) {
        if (ReceiverService.running) { if (!startOnly) ReceiverService.stop(this) }
        else ReceiverService.start(this)
        startButton.postDelayed({ refresh(ReceiverService.statusText) }, 300L)
    }

    /** Play's prominent-disclosure rule for accessibility services: say in the
    /// app what the service does with the screen, and get an explicit "동의"
    /// before sending the user to turn it on. Keep this text in step with the
    /// store listing's "접근성 서비스를 쓰는 이유" and the Console declaration. */
    private fun openAccessibilitySettings() {
        if (Prefs.a11yConsent(this)) {
            startActivity(Intent(Settings.ACTION_ACCESSIBILITY_SETTINGS))
            return
        }
        AlertDialog.Builder(this)
            .setTitle("접근성 서비스 사용 안내")
            .setMessage(
                "Snapfield는 PC 마우스로 이 기기를 조작하게 하려고 접근성 서비스를 사용해요.\n\n" +
                "• PC에서 넘어온 커서를 화면 위에 그려요\n" +
                "• PC의 클릭·드래그·휠을 탭·스와이프·스크롤 동작으로 대신 수행해요\n" +
                "• PC 커서가 있는 동안 화면이 꺼지지 않게 해요 (설정에서 끌 수 있어요)\n" +
                "• PC에서 PrtSc를 누를 때만 화면을 캡처해, 연결된 내 PC로 보내요\n\n" +
                "화면 내용을 읽거나 저장하지 않으며, 어떤 데이터도 개발자나 제3자에게 보내지 않아요. " +
                "통신은 같은 네트워크의 내 기기끼리만 암호화해서 주고받아요.\n\n" +
                "동의하면 접근성 설정이 열려요. 목록에서 Snapfield를 켜 주세요."
            )
            .setPositiveButton("동의") { _, _ ->
                Prefs.setA11yConsent(this)
                startActivity(Intent(Settings.ACTION_ACCESSIBILITY_SETTINGS))
            }
            .setNegativeButton("동의 안 함", null)
            .show().tintButtons()
    }

    private fun copyPin() {
        val cm = getSystemService(CLIPBOARD_SERVICE) as ClipboardManager
        cm.setPrimaryClip(ClipData.newPlainText("Snapfield", Prefs.pin(this)))
        Toast.makeText(this, "연결 코드 복사됨", Toast.LENGTH_SHORT).show()
    }

    private fun confirmRegeneratePin() {
        AlertDialog.Builder(this)
            .setTitle("연결 코드 재발급")
            .setMessage("새 코드는 다음 연결부터 적용됩니다.\nPC에 저장된 이전 코드로는 더 이상 연결할 수 없어요.")
            .setPositiveButton("재발급") { _, _ ->
                Prefs.regeneratePin(this)
                refresh(ReceiverService.statusText)
                Toast.makeText(this, "새 연결 코드가 발급되었습니다", Toast.LENGTH_SHORT).show()
            }
            .setNegativeButton("취소", null)
            .show().tintButtons()
    }

    // ── view builders (no XML, no dependencies) ───────────────────────────────
    private fun addStep(labelText: String, onTap: () -> Unit) {
        val num = TextView(this).apply {
            gravity = Gravity.CENTER
            setTextSize(TypedValue.COMPLEX_UNIT_SP, 10f)
            typeface = Typeface.DEFAULT_BOLD
        }
        val label = text(labelText, 12f, 0xFFEAECF6)
        val go = text("열기 ›", 11f, 0xFF5B87EE, bold = true)
        val row = LinearLayout(this).apply {
            orientation = LinearLayout.HORIZONTAL
            gravity = Gravity.CENTER_VERTICAL
            setPadding(dp(11), dp(9), dp(11), dp(9))
            addView(num, LinearLayout.LayoutParams(dp(20), dp(20)))
            addView(label, LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f).apply { marginStart = dp(9) })
            addView(go)
            setOnClickListener { onTap() }
        }
        checklist.addView(row.withTopMargin(if (stepViews.isEmpty()) 0 else dp(6)))
        stepViews.add(Step(num, label, go, row))
    }

    private fun switchRow(title: String, subtitle: String, checked: Boolean, onChange: (Boolean) -> Unit): LinearLayout {
        val states = arrayOf(intArrayOf(android.R.attr.state_checked), intArrayOf())
        val sw = Switch(this).apply {
            isChecked = checked
            thumbTintList = android.content.res.ColorStateList(states, intArrayOf(0xFF5B87EE.toInt(), 0xFF9A9EAD.toInt()))
            trackTintList = android.content.res.ColorStateList(states, intArrayOf(0xFF2A3A66.toInt(), 0xFF2C2F44.toInt()))
            setOnCheckedChangeListener { _, on -> onChange(on) }
        }
        return LinearLayout(this).apply {
            orientation = LinearLayout.HORIZONTAL
            gravity = Gravity.CENTER_VERTICAL
            addView(LinearLayout(this@MainActivity).apply {
                orientation = LinearLayout.VERTICAL
                addView(text(title, 12f, 0xFFEAECF6, bold = true))
                addView(text(subtitle, 9.5f, 0xFF5B6070))
            }, LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f))
            addView(sw)
        }
    }

    private fun smallButton(label: String, onTap: () -> Unit) = Button(this).apply {
        text = label
        isAllCaps = false
        stateListAnimator = null
        setTextColor(0xFFEAECF6.toInt())
        setTextSize(TypedValue.COMPLEX_UNIT_SP, 11.5f)
        minHeight = 0; minimumHeight = 0; minWidth = dp(64); minimumWidth = dp(64)
        setPadding(dp(14), dp(8), dp(14), dp(8))
        background = GradientDrawable().apply {
            setColor(0xFF1E2030.toInt()); cornerRadius = dp(8).toFloat(); setStroke(dp(1), 0xFF2C2F44.toInt())
        }
        setOnClickListener { onTap() }
    }

    private fun divider() = View(this).apply {
        setBackgroundColor(0xFF1E2030.toInt())
        layoutParams = LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, dp(1))
    }

    private fun card() = LinearLayout(this).apply {
        orientation = LinearLayout.VERTICAL
        setPadding(dp(14), dp(12), dp(14), dp(12))
        background = GradientDrawable().apply {
            setColor(0xFF161620.toInt()); cornerRadius = dp(12).toFloat(); setStroke(dp(1), 0xFF262838.toInt())
        }
    }

    private fun text(value: String, sizeSp: Float, color: Long, bold: Boolean = false, mono: Boolean = false) =
        TextView(this).apply {
            text = value
            setTextColor(color.toInt())
            setTextSize(TypedValue.COMPLEX_UNIT_SP, sizeSp)
            if (bold) typeface = if (mono) Typeface.create(Typeface.MONOSPACE, Typeface.BOLD) else Typeface.DEFAULT_BOLD
            else if (mono) typeface = Typeface.MONOSPACE
            setLineSpacing(0f, 1.25f)
        }

    /** Stock dialog buttons are the platform teal; use the app blue. */
    private fun AlertDialog.tintButtons() {
        getButton(AlertDialog.BUTTON_POSITIVE)?.setTextColor(0xFF5B87EE.toInt())
        getButton(AlertDialog.BUTTON_NEGATIVE)?.setTextColor(0xFF9A9EAD.toInt())
    }

    private fun <T : View> T.withTopMargin(px: Int): T {
        // Keep a height set earlier (the 1dp divider): an empty View left at
        // WRAP_CONTENT measures 0 in a scroll, or the whole viewport with fillViewport.
        layoutParams = LinearLayout.LayoutParams(
            LinearLayout.LayoutParams.MATCH_PARENT,
            layoutParams?.height ?: LinearLayout.LayoutParams.WRAP_CONTENT,
        ).apply { topMargin = px }
        return this
    }

    private fun <T : View> T.withStartMargin(px: Int): T {
        layoutParams = LinearLayout.LayoutParams(
            LinearLayout.LayoutParams.WRAP_CONTENT, LinearLayout.LayoutParams.WRAP_CONTENT
        ).apply { marginStart = px }
        return this
    }

    private fun dp(v: Int): Int =
        TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_DIP, v.toFloat(), resources.displayMetrics).toInt()

    private fun isImeEnabled(): Boolean {
        val imm = getSystemService(INPUT_METHOD_SERVICE) as InputMethodManager
        return imm.enabledInputMethodList.any { it.packageName == packageName }
    }

    private fun isImeSelected(): Boolean {
        val current = Settings.Secure.getString(contentResolver, Settings.Secure.DEFAULT_INPUT_METHOD)
        return current?.startsWith(packageName) == true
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
