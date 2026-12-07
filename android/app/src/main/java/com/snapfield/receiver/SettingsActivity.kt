package com.snapfield.receiver

import android.app.Activity
import android.os.Bundle
import android.widget.Button
import android.widget.LinearLayout
import com.snapfield.receiver.input.KeyboardSwitch
import com.snapfield.receiver.input.SnapfieldAccessibilityService
import com.snapfield.receiver.ui.Palette
import com.snapfield.receiver.ui.card
import com.snapfield.receiver.ui.divider
import com.snapfield.receiver.ui.dp
import com.snapfield.receiver.ui.header
import com.snapfield.receiver.ui.paintChoice
import com.snapfield.receiver.ui.sectionLabel
import com.snapfield.receiver.ui.setScreen
import com.snapfield.receiver.ui.showA11yDisclosure
import com.snapfield.receiver.ui.smallButton
import com.snapfield.receiver.ui.switchRow
import com.snapfield.receiver.ui.text
import com.snapfield.receiver.ui.withTopMargin

/**
 * How this device behaves while the PC drives it: the cursor's size, the
 * keyboard, and when the screen stays on. Kept off the main panel, which is
 * about getting connected (state, setup steps, pairing code).
 */
class SettingsActivity : Activity() {

    private val sizeButtons = mutableListOf<Button>()

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        val root = LinearLayout(this)
        root.addView(header("설정", onBack = { finish() }))

        // ── cursor ────────────────────────────────────────────────────────────
        root.addView(sectionLabel("커서").withTopMargin(dp(20)))
        val cursorCard = card()
        cursorCard.addView(text("커서 크기", 15f, Palette.TEXT, bold = true))
        cursorCard.addView(text("PC에서 넘어온 커서가 이 화면에 그려지는 크기. 고르면 바로 바뀝니다.", 13f, Palette.FAINT))
        val row = LinearLayout(this).apply { orientation = LinearLayout.HORIZONTAL }
        listOf("보통", "크게", "아주 크게").forEachIndexed { i, label ->
            val b = smallButton(label) {
                Prefs.setCursorSize(this, i)
                SnapfieldAccessibilityService.instance?.applyCursorSize()
                paintSizes()
            }.apply { minHeight = dp(44); minimumHeight = dp(44); textSize = 14f }
            sizeButtons.add(b)
            row.addView(b, LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f).apply {
                if (i > 0) marginStart = dp(8)
            })
        }
        cursorCard.addView(row.withTopMargin(dp(12)))
        root.addView(cursorCard.withTopMargin(dp(8)))
        paintSizes()

        // ── keyboard: PC keys need the Snapfield keyboard selected ────────────
        root.addView(sectionLabel("키보드").withTopMargin(dp(20)))
        val keyboardCard = card()
        val supported = KeyboardSwitch.supported
        keyboardCard.addView(switchRow(
            "PC 커서가 오면 키보드 자동 전환",
            if (supported) "커서가 떠나면 원래 키보드로 돌아감. 그동안 화면 자판은 뜨지 않음"
            else "안드로이드 11 이상에서 쓸 수 있음",
            supported && Prefs.autoKeyboard(this) && Prefs.a11yConsentCurrent(this),
        ) { sw, on ->
            // Off while switched: give the user's keyboard back now, or the
            // phone stays on a keyboard with no keys until the cursor leaves.
            if (!on) { Prefs.setAutoKeyboard(this, false); KeyboardSwitch.restore(this); return@switchRow }
            // Switching keyboards is a use of the accessibility service the
            // user must have agreed to; ask before turning it on.
            if (Prefs.a11yConsentCurrent(this)) Prefs.setAutoKeyboard(this, true)
            else showA11yDisclosure(
                onAgree = { Prefs.setAutoKeyboard(this, true) },
                onDecline = { sw.isChecked = false },
            )
        }.apply { if (!supported) (tag as android.widget.Switch).isEnabled = false })
        root.addView(keyboardCard.withTopMargin(dp(8)))

        // ── screen: a sleeping screen can't take gestures ─────────────────────
        root.addView(sectionLabel("화면").withTopMargin(dp(20)))
        val awakeCard = card()
        awakeCard.addView(switchRow(
            "조작 중 화면 유지", "PC 커서가 있는 동안 화면이 꺼지지 않음",
            Prefs.keepAwakeControlled(this),
        ) { _, on -> Prefs.setKeepAwakeControlled(this, on); ReceiverService.instance?.refreshKeepAwake() })
        awakeCard.addView(divider().withTopMargin(dp(12)))
        awakeCard.addView(switchRow(
            "수신 중 항상 화면 유지", "대기 중에도 유지. 배터리 소모 큼",
            Prefs.keepAwakeAlways(this),
        ) { _, on -> Prefs.setKeepAwakeAlways(this, on); ReceiverService.instance?.refreshKeepAwake() }.withTopMargin(dp(12)))
        root.addView(awakeCard.withTopMargin(dp(8)))

        setScreen(root)
    }

    private fun paintSizes() {
        val chosen = Prefs.cursorSize(this)
        sizeButtons.forEachIndexed { i, b -> b.paintChoice(i == chosen) }
    }
}
