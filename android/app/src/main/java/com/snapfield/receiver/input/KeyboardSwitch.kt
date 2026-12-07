package com.snapfield.receiver.input

import android.content.Context
import android.os.Build
import android.provider.Settings
import android.view.inputmethod.InputMethodManager
import com.snapfield.receiver.Prefs

/**
 * Which keyboard is selected, and switching to the Snapfield keyboard and back.
 *
 * Android 11+ lets an enabled accessibility service select an enabled keyboard
 * (SoftKeyboardController.switchToInputMethod), so the app can do it for the
 * user while the PC cursor is here. Older versions only have the system
 * picker. Whenever Snapfield switches on its own, the keyboard it left is
 * kept in [Prefs.restoreIme] and put back when the cursor leaves; the
 * Snapfield keyboard draws no keys, so it must never be left selected by
 * accident (see also [SnapfieldImeService.onStartInput]).
 */
object KeyboardSwitch {

    private fun imm(ctx: Context) = ctx.getSystemService(Context.INPUT_METHOD_SERVICE) as InputMethodManager

    /** The Snapfield keyboard's id, or null while it is not enabled in Settings. */
    fun ourId(ctx: Context): String? =
        imm(ctx).enabledInputMethodList.firstOrNull { it.packageName == ctx.packageName }?.id

    fun isEnabled(ctx: Context) = ourId(ctx) != null

    fun currentId(ctx: Context): String? =
        Settings.Secure.getString(ctx.contentResolver, Settings.Secure.DEFAULT_INPUT_METHOD)

    fun isSelected(ctx: Context) = currentId(ctx)?.startsWith(ctx.packageName + "/") == true

    /** Display name of the selected keyboard ("Gboard"), or null. */
    fun currentLabel(ctx: Context): String? {
        val id = currentId(ctx) ?: return null
        return imm(ctx).enabledInputMethodList.firstOrNull { it.id == id }
            ?.loadLabel(ctx.packageManager)?.toString()
    }

    /** This device can switch without the system picker. */
    val supported get() = Build.VERSION.SDK_INT >= 30

    /** Switching right now would work: Android 11+, accessibility on, keyboard
    /// enabled, and the user agreed to the disclosure that names this use. */
    fun canSwitchDirectly(ctx: Context) =
        supported && SnapfieldAccessibilityService.isEnabled &&
            Prefs.a11yConsentCurrent(ctx) && isEnabled(ctx)

    /** Auto-switch is on and possible. */
    fun autoActive(ctx: Context) = Prefs.autoKeyboard(ctx) && canSwitchDirectly(ctx)

    /**
     * Selects the Snapfield keyboard. With [restoreOnLeave] the keyboard it
     * replaces is remembered and put back by [restore]. Main thread.
     */
    fun switchToSnapfield(ctx: Context, restoreOnLeave: Boolean): Boolean {
        if (!canSwitchDirectly(ctx)) return false
        val id = ourId(ctx) ?: return false
        val current = currentId(ctx)
        if (current == id) return true
        val ok = try {
            SnapfieldAccessibilityService.instance?.switchKeyboard(id) == true
        } catch (_: Exception) { false }
        // Always the keyboard just replaced: a marker left from an earlier
        // session (process killed) may name one the user has since moved off.
        if (ok && restoreOnLeave && current != null) Prefs.setRestoreIme(ctx, current)
        return ok
    }

    /** Puts back the keyboard Snapfield switched away from, if it still holds
    /// the Snapfield keyboard. Main thread. */
    fun restore(ctx: Context) {
        val previous = Prefs.restoreIme(ctx) ?: return
        // The user picked another keyboard meanwhile: that choice stands.
        if (!isSelected(ctx)) { Prefs.setRestoreIme(ctx, null); return }
        val done = try {
            if (supported && SnapfieldAccessibilityService.instance?.switchKeyboard(previous) == true) true
            else SnapfieldImeService.instance?.let { it.switchInputMethod(previous); true } ?: false
        } catch (_: Exception) { false }
        // Not done (no accessibility, keyboard not bound): the marker stays,
        // and the Snapfield keyboard hands back itself at the next text field.
        if (done) Prefs.setRestoreIme(ctx, null)
    }
}
