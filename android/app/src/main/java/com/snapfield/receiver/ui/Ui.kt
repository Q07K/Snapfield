package com.snapfield.receiver.ui

import android.app.Activity
import android.app.Dialog
import android.content.Context
import android.content.res.ColorStateList
import android.graphics.Color
import android.graphics.Typeface
import android.graphics.drawable.ColorDrawable
import android.graphics.drawable.GradientDrawable
import android.os.Build
import android.util.TypedValue
import android.view.Gravity
import android.view.View
import android.view.ViewGroup
import android.view.Window
import android.view.WindowInsets
import android.view.WindowManager
import android.widget.Button
import android.widget.FrameLayout
import android.widget.ImageView
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.Switch
import android.widget.TextView

/**
 * View builders shared by the receiver's screens (no XML layouts, no
 * dependencies), so the main panel, the settings screen and the app's own
 * sheets and dialogs look the same. Sizes follow "7 · 글자 크기와 대비": body
 * text 15sp, hints 13sp, touch targets 44dp and up.
 */
object Palette {
    const val BG = 0xFF0A0A11
    const val CARD = 0xFF161620
    const val CARD_STROKE = 0xFF262838
    const val INSET = 0xFF0F0F18
    const val BUTTON = 0xFF1E2030
    const val BUTTON_STROKE = 0xFF2C2F44
    const val TEXT = 0xFFEAECF6
    const val BODY = 0xFFB4B8C7
    const val SUB = 0xFFA9ADBD
    const val FAINT = 0xFF8A8FA3
    const val ACCENT = 0xFF5B87EE
    const val ACCENT_SOFT = 0xFF7FA2F5
    const val ACCENT_BG = 0xFF1B2440
    const val GOOD = 0xFF5FCF8A
    const val GOOD_BG = 0xFF1B3326
    const val WARN = 0xFFEBB257
    const val WARN_BG = 0xFF2A2112
    /** Destructive-but-recoverable actions (재발급), as on the desktop app. */
    const val AMBER = 0xFFEBA956
    const val ON_AMBER = 0xFF1A1206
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

fun rounded(color: Long, radiusPx: Int, stroke: Long? = null, strokePx: Int = 0) = GradientDrawable().apply {
    setColor(color.toInt()); cornerRadius = radiusPx.toFloat()
    if (stroke != null) setStroke(strokePx, stroke.toInt())
}

fun Context.card() = LinearLayout(this).apply {
    orientation = LinearLayout.VERTICAL
    setPadding(dp(16), dp(14), dp(16), dp(14))
    background = rounded(Palette.CARD, dp(14), Palette.CARD_STROKE, dp(1))
}

/** A small caption above a group of cards ("커서", "화면" …). */
fun Context.sectionLabel(value: String) = text(value, 12.5f, Palette.SUB, bold = true)

/** A line icon from res/drawable, tinted. */
fun Context.icon(res: Int, color: Long, sizeDp: Int = 20) = ImageView(this).apply {
    setImageResource(res)
    imageTintList = ColorStateList.valueOf(color.toInt())
    layoutParams = LinearLayout.LayoutParams(dp(sizeDp), dp(sizeDp))
    importantForAccessibility = View.IMPORTANT_FOR_ACCESSIBILITY_NO
}

/** An icon on a rounded (or round) tile: step markers, sheet titles, the hero. */
fun Context.iconTile(res: Int, fg: Long, bg: Long, boxDp: Int = 32, iconDp: Int = 18, oval: Boolean = false) =
    FrameLayout(this).apply {
        background = GradientDrawable().apply {
            setColor(bg.toInt())
            if (oval) shape = GradientDrawable.OVAL else cornerRadius = dp(boxDp * 9 / 32).toFloat()
        }
        addView(icon(res, fg, iconDp), FrameLayout.LayoutParams(dp(iconDp), dp(iconDp), Gravity.CENTER))
        layoutParams = LinearLayout.LayoutParams(dp(boxDp), dp(boxDp))
    }

/** Repaints an [iconTile]. */
fun FrameLayout.paintTile(res: Int, fg: Long, bg: Long) {
    (getChildAt(0) as ImageView).apply {
        setImageResource(res); imageTintList = ColorStateList.valueOf(fg.toInt())
    }
    (background as GradientDrawable).setColor(bg.toInt())
}

private fun Button.base(label: String, sizeSp: Float, heightDp: Int) {
    text = label
    isAllCaps = false
    stateListAnimator = null
    setTextSize(TypedValue.COMPLEX_UNIT_SP, sizeSp)
    minHeight = context.dp(heightDp); minimumHeight = context.dp(heightDp)
    minWidth = 0; minimumWidth = 0
    gravity = Gravity.CENTER
}

/** Leading line icon on a button, tinted like its text. */
fun Button.setIcon(res: Int?, sizeDp: Int = 18) {
    val d = res?.let { context.getDrawable(it)?.mutate() }
    d?.setBounds(0, 0, context.dp(sizeDp), context.dp(sizeDp))
    setCompoundDrawablesRelative(d, null, null, null)
    compoundDrawablePadding = context.dp(6)
    compoundDrawableTintList = textColors
    // A start drawable sits at the padding edge, far from centred text on a
    // full-width button; pad both sides so icon and label stay together.
    if (getTag(com.snapfield.receiver.R.id.tag_icon_center) == null) {
        setTag(com.snapfield.receiver.R.id.tag_icon_center, true)
        addOnLayoutChangeListener { v, _, _, _, _, _, _, _, _ -> (v as Button).centerIconAndText() }
    }
    post { centerIconAndText() }
}


private fun Button.centerIconAndText() {
    val icon = compoundDrawablesRelative[0] ?: return
    if (width == 0) return
    val content = paint.measureText(text.toString()) + icon.bounds.width() + compoundDrawablePadding
    val side = ((width - content) / 2).toInt().coerceAtLeast(context.dp(12))
    if (paddingStart != side || paddingEnd != side) setPaddingRelative(side, paddingTop, side, paddingBottom)
}

fun Context.smallButton(label: String, iconRes: Int? = null, onTap: () -> Unit) = Button(this).apply {
    base(label, 13.5f, 40)
    setPadding(dp(14), 0, dp(14), 0)
    paintChoice(false)
    setIcon(iconRes, 16)
    setOnClickListener { onTap() }
}

/** Selected (app blue) or plain look for a button in a choice row. */
fun Button.paintChoice(selected: Boolean) {
    setTextColor((if (selected) 0xFFFFFFFF else Palette.TEXT).toInt())
    typeface = if (selected) Typeface.DEFAULT_BOLD else Typeface.DEFAULT
    background = if (selected) rounded(Palette.ACCENT, context.dp(10))
        else rounded(Palette.BUTTON, context.dp(10), Palette.BUTTON_STROKE, context.dp(1))
    compoundDrawableTintList = textColors
}

/** Full-width action: filled ([fill]) or, with fill = null, outlined. */
fun Context.bigButton(label: String, fill: Long?, textColor: Long, iconRes: Int? = null, heightDp: Int = 48,
                      onTap: () -> Unit) = Button(this).apply {
    base(label, 15f, heightDp)
    typeface = Typeface.DEFAULT_BOLD
    setTextColor(textColor.toInt())
    background = if (fill != null) rounded(fill, dp(12)) else rounded(Palette.BUTTON, dp(12), Palette.BUTTON_STROKE, dp(1))
    setIcon(iconRes)
    setOnClickListener { onTap() }
}

/** A quiet text-only action (나중에, 취소). */
fun Context.textButton(label: String, onTap: () -> Unit) = Button(this).apply {
    base(label, 14f, 44)
    setTextColor(Palette.SUB.toInt())
    background = null
    setOnClickListener { onTap() }
}

fun Context.divider() = View(this).apply {
    setBackgroundColor(Palette.BUTTON.toInt())
    layoutParams = LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, dp(1))
}

fun Context.switchRow(title: String, subtitle: String, checked: Boolean, onChange: (Switch, Boolean) -> Unit): LinearLayout {
    val states = arrayOf(intArrayOf(android.R.attr.state_checked), intArrayOf())
    val sw = Switch(this).apply {
        isChecked = checked
        thumbTintList = ColorStateList(states, intArrayOf(Palette.ACCENT.toInt(), Palette.SUB.toInt()))
        trackTintList = ColorStateList(states, intArrayOf(0xFF2A3A66.toInt(), Palette.BUTTON_STROKE.toInt()))
        minHeight = dp(44)
    }
    sw.setOnCheckedChangeListener { _, on -> onChange(sw, on) }
    val ctx = this
    return LinearLayout(this).apply {
        orientation = LinearLayout.HORIZONTAL
        gravity = Gravity.CENTER_VERTICAL
        addView(LinearLayout(ctx).apply {
            orientation = LinearLayout.VERTICAL
            addView(ctx.text(title, 15f, Palette.TEXT, bold = true))
            addView(ctx.text(subtitle, 13f, Palette.FAINT))
        }, LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f).apply { marginEnd = dp(10) })
        addView(sw)
        tag = sw
    }
}

/** Screen title row: an optional back chevron, the title, an optional trailing view. */
fun Activity.header(title: String, onBack: (() -> Unit)? = null, trailing: View? = null) =
    LinearLayout(this).apply {
        orientation = LinearLayout.HORIZONTAL
        gravity = Gravity.CENTER_VERTICAL
        // Full width, so the title's weight pushes the trailing view to the edge.
        layoutParams = LinearLayout.LayoutParams(
            LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT)
        if (onBack != null) addView(FrameLayout(this@header).apply {
            addView(icon(com.snapfield.receiver.R.drawable.ic_chevron_left, Palette.TEXT, 24),
                FrameLayout.LayoutParams(dp(24), dp(24), Gravity.CENTER_VERTICAL or Gravity.START))
            contentDescription = "뒤로"
            isClickable = true
            setOnClickListener { onBack() }
        }, LinearLayout.LayoutParams(dp(44), dp(44)).apply { marginStart = -dp(4) })
        addView(text(title, 24f, Palette.TEXT, bold = true),
            LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f))
        if (trailing != null) addView(trailing)
    }

/** A square icon-only button for the header (설정). */
fun Context.iconButton(res: Int, label: String, onTap: () -> Unit) = FrameLayout(this).apply {
    background = rounded(Palette.BUTTON, dp(12), Palette.BUTTON_STROKE, dp(1))
    addView(icon(res, Palette.TEXT, 22), FrameLayout.LayoutParams(dp(22), dp(22), Gravity.CENTER))
    contentDescription = label
    isClickable = true
    setOnClickListener { onTap() }
    layoutParams = LinearLayout.LayoutParams(dp(44), dp(44))
}

/** Shows [root] as the screen: scrollable, dark, padded clear of the system bars. */
fun Activity.setScreen(root: LinearLayout) {
    root.orientation = LinearLayout.VERTICAL
    root.setBackgroundColor(Palette.BG.toInt())
    root.setPadding(dp(18), dp(36), dp(18), dp(22))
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
            root.setPadding(dp(18), dp(36), dp(18), dp(22) + bars.bottom)
            insets
        }
    }
    setContentView(scroll)
}

// ── the app's own sheets and dialogs ─────────────────────────────────────────
// The stock AlertDialog is the light platform dialog on some devices and the
// platform teal everywhere; these keep the app's colours.

private fun Activity.bareDialog(): Dialog = Dialog(this).apply {
    requestWindowFeature(Window.FEATURE_NO_TITLE)
    window?.setBackgroundDrawable(ColorDrawable(Color.TRANSPARENT))
    window?.addFlags(WindowManager.LayoutParams.FLAG_DIM_BEHIND)
    window?.setDimAmount(0.66f)
}

/**
 * A sheet that slides up from the bottom ("5 · 키보드 바꾸기", "6-B"). [build]
 * fills the column and gets a dismiss callback.
 */
fun Activity.appSheet(build: LinearLayout.(dismiss: () -> Unit) -> Unit): Dialog {
    val dialog = bareDialog()
    val column = LinearLayout(this).apply {
        orientation = LinearLayout.VERTICAL
        background = GradientDrawable().apply {
            setColor(Palette.CARD.toInt())
            val r = dp(20).toFloat()
            cornerRadii = floatArrayOf(r, r, r, r, 0f, 0f, 0f, 0f)
        }
        setPadding(dp(20), dp(10), dp(20), dp(22))
        addView(View(this@appSheet).apply { background = rounded(Palette.BUTTON_STROKE, dp(2)) },
            LinearLayout.LayoutParams(dp(36), dp(4)).apply { gravity = Gravity.CENTER_HORIZONTAL; bottomMargin = dp(14) })
    }
    column.build { dialog.dismiss() }
    // The sheet's own window reaches under the gesture bar on edge-to-edge
    // Android; keep the buttons above it.
    // The dialog's own decor doesn't pass insets down; the activity's window
    // knows the gesture-bar height.
    if (Build.VERSION.SDK_INT >= 30) {
        val bottom = window.decorView.rootWindowInsets
            ?.getInsets(WindowInsets.Type.navigationBars())?.bottom ?: 0
        column.setPadding(dp(20), dp(10), dp(20), dp(22) + bottom)
    }
    dialog.setContentView(column)
    dialog.window?.apply {
        setLayout(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT)
        setGravity(Gravity.BOTTOM)
        setWindowAnimations(android.R.style.Animation_InputMethod)
        // Reach down under the gesture bar (dialogs stop above it by default,
        // leaving a black strip); the content's inset padding lifts the buttons.
        if (Build.VERSION.SDK_INT >= 30) {
            setDecorFitsSystemWindows(false)
            attributes = attributes.apply { fitInsetsTypes = 0 }
        }
    }
    dialog.show()
    return dialog
}

/** The title row of a sheet: an icon tile and the title. */
fun Context.sheetTitle(title: String, iconRes: Int, fg: Long, bg: Long) = LinearLayout(this).apply {
    orientation = LinearLayout.HORIZONTAL
    gravity = Gravity.CENTER_VERTICAL
    addView(iconTile(iconRes, fg, bg, 40, 22))
    addView(text(title, 18f, Palette.TEXT, bold = true),
        LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f).apply { marginStart = dp(12) })
}

/** A ScrollView that stops growing at [maxPx]. */
private class CappedScroll(context: Context, private val maxPx: Int) : ScrollView(context) {
    override fun onMeasure(widthMeasureSpec: Int, heightMeasureSpec: Int) =
        super.onMeasure(widthMeasureSpec, MeasureSpec.makeMeasureSpec(maxPx, MeasureSpec.AT_MOST))
}

/**
 * A centred card dialog ("6-A"): title, scrollable message, a quiet cancel
 * and a filled confirm on the right.
 */
fun Activity.appDialog(
    title: String, message: CharSequence,
    confirm: String, confirmFill: Long, confirmText: Long,
    cancel: String, onConfirm: () -> Unit, onCancel: () -> Unit = {},
): Dialog {
    val dialog = bareDialog()
    var confirmed = false
    val column = LinearLayout(this).apply {
        orientation = LinearLayout.VERTICAL
        background = rounded(Palette.CARD, dp(16), Palette.CARD_STROKE, dp(1))
        setPadding(dp(20), dp(22), dp(20), dp(16))
        addView(text(title, 18f, Palette.TEXT, bold = true))
        val body = text("", 14.5f, Palette.BODY).apply { text = message; setLineSpacing(0f, 1.4f) }
        addView(CappedScroll(this@appDialog, (resources.displayMetrics.heightPixels * 0.55f).toInt()).apply {
            addView(body)
        }.withTopMargin(dp(10)))
        val buttons = LinearLayout(this@appDialog).apply {
            orientation = LinearLayout.HORIZONTAL
            gravity = Gravity.END
            addView(Button(this@appDialog).apply {
                base(cancel, 14f, 44)
                setPadding(dp(18), 0, dp(18), 0)
                setTextColor(Palette.TEXT.toInt())
                background = rounded(0x00000000, dp(10), Palette.BUTTON_STROKE, dp(1))
                setOnClickListener { dialog.dismiss() }
            })
            addView(Button(this@appDialog).apply {
                base(confirm, 14f, 44)
                setPadding(dp(18), 0, dp(18), 0)
                typeface = Typeface.DEFAULT_BOLD
                setTextColor(confirmText.toInt())
                background = rounded(confirmFill, dp(10))
                setOnClickListener { confirmed = true; dialog.dismiss(); onConfirm() }
            }.withStartMargin(dp(8)))
        }
        addView(buttons.withTopMargin(dp(16)))
    }
    dialog.setContentView(column)
    dialog.setOnDismissListener { if (!confirmed) onCancel() }
    dialog.window?.setLayout(resources.displayMetrics.widthPixels - dp(48), ViewGroup.LayoutParams.WRAP_CONTENT)
    dialog.show()
    return dialog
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
