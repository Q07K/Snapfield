package com.snapfield.receiver.ui

import android.app.Activity
import android.app.AlertDialog
import android.content.Context
import android.graphics.Typeface
import android.graphics.drawable.GradientDrawable
import android.os.Build
import android.util.TypedValue
import android.view.Gravity
import android.view.View
import android.view.WindowInsets
import android.widget.Button
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.Switch
import android.widget.TextView

/**
 * View builders shared by the receiver's screens (no XML, no dependencies),
 * so the main panel and the settings screen look the same.
 */
object Palette {
    const val BG = 0xFF0A0A11
    const val CARD = 0xFF161620
    const val CARD_STROKE = 0xFF262838
    const val BUTTON = 0xFF1E2030
    const val BUTTON_STROKE = 0xFF2C2F44
    const val TEXT = 0xFFEAECF6
    const val SUB = 0xFF9A9EAD
    const val FAINT = 0xFF5B6070
    const val ACCENT = 0xFF5B87EE
    const val GOOD = 0xFF5FCF8A
    const val WARN = 0xFFEBB257
    const val DANGER = 0xFFE46D6D
}

fun Context.dp(v: Int): Int =
    TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_DIP, v.toFloat(), resources.displayMetrics).toInt()

fun Context.text(value: String, sizeSp: Float, color: Long, bold: Boolean = false, mono: Boolean = false) =
    TextView(this).apply {
        text = value
        setTextColor(color.toInt())
        setTextSize(TypedValue.COMPLEX_UNIT_SP, sizeSp)
        if (bold) typeface = if (mono) Typeface.create(Typeface.MONOSPACE, Typeface.BOLD) else Typeface.DEFAULT_BOLD
        else if (mono) typeface = Typeface.MONOSPACE
        setLineSpacing(0f, 1.25f)
    }

fun Context.card() = LinearLayout(this).apply {
    orientation = LinearLayout.VERTICAL
    setPadding(dp(14), dp(12), dp(14), dp(12))
    background = GradientDrawable().apply {
        setColor(Palette.CARD.toInt()); cornerRadius = dp(12).toFloat(); setStroke(dp(1), Palette.CARD_STROKE.toInt())
    }
}

/** A small caption above a group of cards ("커서", "화면" …). */
fun Context.sectionLabel(value: String) = text(value, 11f, Palette.SUB, bold = true)

fun Context.smallButton(label: String, onTap: () -> Unit) = Button(this).apply {
    text = label
    isAllCaps = false
    stateListAnimator = null
    setTextColor(Palette.TEXT.toInt())
    setTextSize(TypedValue.COMPLEX_UNIT_SP, 11.5f)
    minHeight = 0; minimumHeight = 0; minWidth = dp(64); minimumWidth = dp(64)
    setPadding(dp(14), dp(8), dp(14), dp(8))
    paintChoice(false)
    setOnClickListener { onTap() }
}

/** Selected (app blue) or plain look for a button in a choice row. */
fun Button.paintChoice(selected: Boolean) {
    setTextColor((if (selected) 0xFFFFFFFF else Palette.TEXT).toInt())
    typeface = if (selected) Typeface.DEFAULT_BOLD else Typeface.DEFAULT
    background = GradientDrawable().apply {
        cornerRadius = context.dp(8).toFloat()
        if (selected) setColor(Palette.ACCENT.toInt())
        else { setColor(Palette.BUTTON.toInt()); setStroke(context.dp(1), Palette.BUTTON_STROKE.toInt()) }
    }
}

fun Context.divider() = View(this).apply {
    setBackgroundColor(Palette.BUTTON.toInt())
    layoutParams = LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, dp(1))
}

fun Context.switchRow(title: String, subtitle: String, checked: Boolean, onChange: (Boolean) -> Unit): LinearLayout {
    val states = arrayOf(intArrayOf(android.R.attr.state_checked), intArrayOf())
    val sw = Switch(this).apply {
        isChecked = checked
        thumbTintList = android.content.res.ColorStateList(states, intArrayOf(Palette.ACCENT.toInt(), Palette.SUB.toInt()))
        trackTintList = android.content.res.ColorStateList(states, intArrayOf(0xFF2A3A66.toInt(), Palette.BUTTON_STROKE.toInt()))
        setOnCheckedChangeListener { _, on -> onChange(on) }
    }
    val ctx = this
    return LinearLayout(this).apply {
        orientation = LinearLayout.HORIZONTAL
        gravity = Gravity.CENTER_VERTICAL
        addView(LinearLayout(ctx).apply {
            orientation = LinearLayout.VERTICAL
            addView(ctx.text(title, 12f, Palette.TEXT, bold = true))
            addView(ctx.text(subtitle, 9.5f, Palette.FAINT))
        }, LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f))
        addView(sw)
    }
}

/** Screen title row: an optional back arrow, the title, an optional trailing view. */
fun Activity.header(title: String, onBack: (() -> Unit)? = null, trailing: View? = null) =
    LinearLayout(this).apply {
        orientation = LinearLayout.HORIZONTAL
        gravity = Gravity.CENTER_VERTICAL
        // Full width, so the title's weight pushes the trailing view to the edge.
        layoutParams = LinearLayout.LayoutParams(
            LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT)
        if (onBack != null) addView(text("‹", 26f, Palette.TEXT).apply {
            setPadding(0, 0, dp(12), dp(2))
            contentDescription = "뒤로"
            setOnClickListener { onBack() }
        })
        addView(text(title, 22f, Palette.TEXT, bold = true),
            LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f))
        if (trailing != null) addView(trailing)
    }

/** Shows [root] as the screen: scrollable, dark, padded clear of the system bars. */
fun Activity.setScreen(root: LinearLayout) {
    root.orientation = LinearLayout.VERTICAL
    root.setBackgroundColor(Palette.BG.toInt())
    root.setPadding(dp(22), dp(40), dp(22), dp(22))
    // fillViewport + background: when the content is shorter than the screen
    // the window's gray default showed below it.
    val scroll = ScrollView(this).apply {
        isFillViewport = true
        setBackgroundColor(Palette.BG.toInt())
        addView(root)
    }
    // targetSdk 35+ draws under the status and navigation bars on Android 15+
    // (edge-to-edge, no opt-out at 36); older versions keep fitting the window
    // to the bars as before. The top inset pads the ScrollView itself
    // (clipped), so scrolled content stops under the status bar instead of
    // running over the clock; the bottom one pads the content, which may
    // scroll behind the gesture bar as usual.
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
}

/** Stock dialog buttons are the platform teal; use the app blue. */
fun AlertDialog.tintButtons() {
    getButton(AlertDialog.BUTTON_POSITIVE)?.setTextColor(Palette.ACCENT.toInt())
    getButton(AlertDialog.BUTTON_NEGATIVE)?.setTextColor(Palette.SUB.toInt())
}

fun <T : View> T.withTopMargin(px: Int): T {
    // Keep a height set earlier (the 1dp divider): an empty View left at
    // WRAP_CONTENT measures 0 in a scroll, or the whole viewport with fillViewport.
    layoutParams = LinearLayout.LayoutParams(
        LinearLayout.LayoutParams.MATCH_PARENT,
        layoutParams?.height ?: LinearLayout.LayoutParams.WRAP_CONTENT,
    ).apply { topMargin = px }
    return this
}

fun <T : View> T.withStartMargin(px: Int): T {
    layoutParams = LinearLayout.LayoutParams(
        LinearLayout.LayoutParams.WRAP_CONTENT, LinearLayout.LayoutParams.WRAP_CONTENT
    ).apply { marginStart = px }
    return this
}
