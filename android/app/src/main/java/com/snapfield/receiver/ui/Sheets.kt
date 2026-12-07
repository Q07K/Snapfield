package com.snapfield.receiver.ui

import android.app.Activity
import android.content.Intent
import android.graphics.Paint
import android.provider.Settings
import android.view.Gravity
import android.view.inputmethod.InputMethodManager
import android.widget.LinearLayout
import android.widget.TextView
import android.widget.Toast
import com.snapfield.receiver.Prefs
import com.snapfield.receiver.R
import com.snapfield.receiver.ReceiverService
import com.snapfield.receiver.input.KeyboardSwitch
import com.snapfield.receiver.input.SnapfieldAccessibilityService

/**
 * Play's prominent-disclosure rule for accessibility services: say in the app
 * what the service does, and get an explicit "동의" before relying on it.
 * Keep this text in step with the store listing's "접근성 서비스를 쓰는 이유",
 * the Console declaration and `accessibility_desc`. Adding a use here means
 * raising [Prefs.A11Y_CONSENT_VERSION].
 */
fun Activity.showA11yDisclosure(onAgree: () -> Unit, onDecline: () -> Unit = {}) {
    appDialog(
        title = "접근성 서비스 사용 안내",
        message = "Snapfield는 PC 마우스와 키보드로 이 기기를 조작하게 하려고 접근성 서비스를 사용해요.\n\n" +
            "• PC에서 넘어온 커서를 화면 위에 그려요\n" +
            "• PC의 클릭·드래그·휠을 탭·스와이프·스크롤 동작으로 대신 수행해요\n" +
            "• PC 커서가 있는 동안 키보드를 Snapfield 키보드로 바꾸고, 커서가 떠나면 원래 키보드로 되돌려요 (설정에서 끌 수 있어요)\n" +
            "• PC 커서가 있는 동안 화면이 꺼지지 않게 해요 (설정에서 끌 수 있어요)\n" +
            "• PC에서 PrtSc를 누를 때만 화면을 캡처해, 연결된 내 PC로 보내요\n\n" +
            "화면 내용을 읽거나 저장하지 않으며, 어떤 데이터도 개발자나 제3자에게 보내지 않아요. " +
            "통신은 같은 네트워크의 내 기기끼리만 암호화해서 주고받아요.",
        confirm = "동의", confirmFill = Palette.ACCENT, confirmText = 0xFFFFFFFF,
        cancel = "동의 안 함",
        onConfirm = { Prefs.setA11yConsent(this); onAgree() },
        onCancel = onDecline,
    )
}

/** Accessibility settings, behind the disclosure the first time. */
fun Activity.openAccessibilitySettings() {
    val open = { startActivity(Intent(Settings.ACTION_ACCESSIBILITY_SETTINGS)) }
    if (Prefs.a11yConsent(this)) open() else showA11yDisclosure(onAgree = open)
}

private fun Activity.numberedStep(n: Int, label: String, current: Boolean) = LinearLayout(this).apply {
    orientation = LinearLayout.HORIZONTAL
    gravity = Gravity.CENTER_VERTICAL
    addView(text("$n", 12.5f, if (current) 0xFFFFFFFF else Palette.SUB, bold = true).apply {
        gravity = Gravity.CENTER
        background = android.graphics.drawable.GradientDrawable().apply {
            shape = android.graphics.drawable.GradientDrawable.OVAL
            setColor((if (current) Palette.ACCENT else Palette.BUTTON).toInt())
        }
    }, LinearLayout.LayoutParams(dp(24), dp(24)))
    addView(text(label, 14.5f, Palette.TEXT),
        LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f).apply { marginStart = dp(10) })
}

private fun Activity.keyValueRow(key: String, value: TextView) = LinearLayout(this).apply {
    orientation = LinearLayout.HORIZONTAL
    gravity = Gravity.CENTER_VERTICAL
    setPadding(dp(14), dp(12), dp(14), dp(12))
    addView(text(key, 13.5f, Palette.SUB), LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f))
    addView(value)
}

private fun Activity.insetBox() = LinearLayout(this).apply {
    orientation = LinearLayout.VERTICAL
    background = rounded(Palette.INSET, dp(12), Palette.CARD_STROKE, dp(1))
}

/**
 * Getting the Snapfield keyboard selected ("5 · 키보드 바꾸기"), whichever way
 * this device allows:
 *  - not enabled yet → the keyboard list in Settings;
 *  - Android 11+ with accessibility on → one tap, and back when the cursor leaves;
 *  - otherwise → what to pick, then the system picker.
 */
fun Activity.showKeyboardSheet(onChanged: () -> Unit = {}) {
    val live = ReceiverService.stateKind == "live"
    when {
        !KeyboardSwitch.isEnabled(this) -> appSheet { dismiss ->
            addView(sheetTitle("Snapfield 키보드 켜기", R.drawable.ic_keyboard, Palette.ACCENT_SOFT, Palette.ACCENT_BG))
            addView(text("PC에서 친 글자를 받으려면 Snapfield 키보드가 필요해요. 화면에는 자판이 뜨지 않아요.",
                14.5f, Palette.BODY).withTopMargin(dp(14)))
            addView(numberedStep(1, "키보드 목록에서 Snapfield를 켜세요", true).withTopMargin(dp(14)))
            addView(numberedStep(2,
                if (KeyboardSwitch.supported) "돌아오면 PC 커서가 올 때 앱이 알아서 바꿔요"
                else "돌아와서 입력할 때 Snapfield를 고르세요", false).withTopMargin(dp(8)))
            addView(bigButton("키보드 목록 열기", Palette.ACCENT, 0xFFFFFFFF) {
                dismiss(); startActivity(Intent(Settings.ACTION_INPUT_METHOD_SETTINGS))
            }.withTopMargin(dp(18)))
            addView(textButton("나중에") { dismiss() }.withTopMargin(dp(6)))
        }

        KeyboardSwitch.supported && SnapfieldAccessibilityService.isEnabled -> appSheet { dismiss ->
            val currentName = KeyboardSwitch.currentLabel(this@showKeyboardSheet) ?: "지금 키보드"
            addView(sheetTitle("키보드 바꾸기", R.drawable.ic_keyboard, Palette.ACCENT_SOFT, Palette.ACCENT_BG))
            addView(text("PC에서 친 글자를 받으려면 Snapfield 키보드가 필요해요. 화면에는 자판이 뜨지 않아요.",
                14.5f, Palette.BODY).withTopMargin(dp(14)))
            val box = insetBox()
            box.addView(keyValueRow("지금 키보드", text(currentName, 14.5f, Palette.TEXT, bold = true)))
            box.addView(divider())
            box.addView(keyValueRow("바꿀 키보드", text("Snapfield", 14.5f, Palette.ACCENT_SOFT, bold = true).apply {
                val d = getDrawable(R.drawable.ic_keyboard)?.mutate()?.apply { setBounds(0, 0, dp(16), dp(16)) }
                setCompoundDrawablesRelative(d, null, null, null)
                compoundDrawablePadding = dp(6)
                compoundDrawableTintList = textColors
            }))
            addView(box.withTopMargin(dp(14)))
            val ctx = this@showKeyboardSheet
            // Switching through accessibility is a use the user must have
            // agreed to (disclosure version 2).
            val withConsent = { action: () -> Unit ->
                if (Prefs.a11yConsentCurrent(ctx)) action()
                else { dismiss(); showA11yDisclosure(onAgree = { showKeyboardSheet(onChanged) }) }
            }
            if (live) {
                // The PC is here now: switch, and give the keyboard back when
                // the cursor leaves.
                addView(bigButton("Snapfield 키보드로 바꾸기", Palette.ACCENT, 0xFFFFFFFF) {
                    withConsent {
                        dismiss()
                        if (!KeyboardSwitch.switchToSnapfield(ctx, restoreOnLeave = true))
                            Toast.makeText(ctx, "키보드를 바꾸지 못했습니다", Toast.LENGTH_SHORT).show()
                        onChanged()
                    }
                }.withTopMargin(dp(18)))
                addView(textButton("나중에") { dismiss() }.withTopMargin(dp(6)))
                addView(text("PC 커서가 이 기기를 떠나면 ${currentName}로 돌아가요",
                    13f, Palette.FAINT).apply { gravity = Gravity.CENTER }.withTopMargin(dp(4)))
            } else {
                // No PC cursor yet: switching now would leave a keyboard with
                // no keys and nothing to give it back. Set up the automatic
                // switch instead.
                val autoOn = Prefs.autoKeyboard(ctx) && Prefs.a11yConsentCurrent(ctx)
                addView(bigButton(if (autoOn) "확인" else "자동 전환 켜기", Palette.ACCENT, 0xFFFFFFFF) {
                    if (autoOn) dismiss()
                    else withConsent {
                        dismiss()
                        Prefs.setAutoKeyboard(ctx, true)
                        Toast.makeText(ctx, "PC 커서가 오면 키보드를 자동으로 바꿉니다", Toast.LENGTH_SHORT).show()
                        onChanged()
                    }
                }.withTopMargin(dp(18)))
                if (!autoOn) addView(textButton("나중에") { dismiss() }.withTopMargin(dp(6)))
                addView(text("PC 커서가 오면 Snapfield 키보드로 바꾸고, 떠나면 ${currentName}로 되돌려요",
                    13f, Palette.FAINT).apply { gravity = Gravity.CENTER }.withTopMargin(dp(if (autoOn) 12 else 4)))
            }
        }

        else -> appSheet { dismiss ->
            addView(sheetTitle("PC 키 입력을 받으려면", R.drawable.ic_keyboard, Palette.ACCENT_SOFT, Palette.ACCENT_BG))
            addView(text("입력칸에서는 Snapfield 키보드로 바꿔야 PC에서 친 글자가 들어갑니다.",
                14.5f, Palette.BODY).withTopMargin(dp(14)))
            addView(numberedStep(1, "다음 창에서 Snapfield를 고르세요", true).withTopMargin(dp(14)))
            addView(numberedStep(2, "다 쓰면 같은 방법으로 원래 키보드로", false).withTopMargin(dp(8)))
            if (KeyboardSwitch.supported)
                addView(text("접근성 권한을 켜 두면 PC 커서가 올 때 앱이 알아서 바꿔요.",
                    13f, Palette.FAINT).withTopMargin(dp(12)))
            addView(bigButton("키보드 고르기", Palette.ACCENT, 0xFFFFFFFF) {
                dismiss()
                // The picker only opens for the focused IME client; give the
                // window focus back from the sheet first.
                window.decorView.postDelayed({
                    (getSystemService(android.content.Context.INPUT_METHOD_SERVICE) as InputMethodManager).showInputMethodPicker()
                }, 400L)
            }.withTopMargin(dp(18)))
            addView(textButton("나중에") { dismiss() }.withTopMargin(dp(6)))
        }
    }
}

/** "6-B": confirm a new pairing code, showing the one that stops working. */
fun Activity.showRegenerateSheet(onDone: () -> Unit) {
    appSheet { dismiss ->
        addView(sheetTitle("연결 코드 재발급", R.drawable.ic_refresh, Palette.AMBER, Palette.WARN_BG))
        addView(text("새 코드는 다음 연결부터 적용됩니다. PC에 저장된 이전 코드로는 더 이상 연결할 수 없어요.",
            14.5f, Palette.BODY).withTopMargin(dp(14)))
        val box = insetBox()
        box.addView(keyValueRow("지금 코드", text(Prefs.pin(this@showRegenerateSheet), 17f, Palette.SUB, bold = true, mono = true).apply {
            paintFlags = paintFlags or Paint.STRIKE_THRU_TEXT_FLAG
            letterSpacing = 0.2f
        }))
        addView(box.withTopMargin(dp(14)))
        addView(bigButton("새 코드 받기", Palette.AMBER, Palette.ON_AMBER) {
            dismiss()
            Prefs.regeneratePin(this@showRegenerateSheet)
            onDone()
            Toast.makeText(this@showRegenerateSheet, "새 연결 코드가 발급되었습니다", Toast.LENGTH_SHORT).show()
        }.withTopMargin(dp(18)))
        addView(textButton("취소") { dismiss() }.withTopMargin(dp(6)))
    }
}
