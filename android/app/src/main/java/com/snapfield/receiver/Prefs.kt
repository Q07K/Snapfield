package com.snapfield.receiver

import android.content.Context
import kotlin.random.Random

/** Tiny settings store: pairing code + keep-awake switches. */
object Prefs {
    private const val FILE = "snapfield"

    private fun sp(context: Context) = context.getSharedPreferences(FILE, Context.MODE_PRIVATE)

    fun pin(context: Context): String {
        sp(context).getString("pin", null)?.let { return it }
        return regeneratePin(context)
    }

    /** Issues a fresh pairing code; applies from the next handshake on. */
    fun regeneratePin(context: Context): String {
        val pin = Random.nextInt(100000, 1000000).toString()
        sp(context).edit().putString("pin", pin).apply()
        return pin
    }

    /** Keep the screen on while the PC cursor is on this device (default on —
    /// a sleeping screen can't take gestures, which reads as "it broke"). */
    fun keepAwakeControlled(context: Context) = sp(context).getBoolean("keepAwakeControlled", true)
    fun setKeepAwakeControlled(context: Context, on: Boolean) =
        sp(context).edit().putBoolean("keepAwakeControlled", on).apply()

    /** The user agreed to the in-app accessibility disclosure (Play's prominent
    /// disclosure rule): set by the "동의" button, never by dismissing it.
    /// Versioned: 1 = cursor, gestures, keep-awake, PrtSc; 2 adds switching the
    /// keyboard. A use added to the disclosure needs a fresh "동의" before the
    /// app relies on it, so the keyboard switch checks for 2. */
    const val A11Y_CONSENT_VERSION = 2

    fun a11yConsentVersion(context: Context): Int {
        val s = sp(context)
        return s.getInt("a11yConsentVersion", if (s.getBoolean("a11yConsent", false)) 1 else 0)
    }
    fun a11yConsent(context: Context) = a11yConsentVersion(context) > 0
    fun setA11yConsent(context: Context) =
        sp(context).edit().putBoolean("a11yConsent", true).putInt("a11yConsentVersion", A11Y_CONSENT_VERSION).apply()
    /** Consented to the current disclosure text, keyboard switching included. */
    fun a11yConsentCurrent(context: Context) = a11yConsentVersion(context) >= A11Y_CONSENT_VERSION

    /** Switch to the Snapfield keyboard while the PC cursor is here and back
    /// when it leaves (Android 11+, needs the current consent). Default on. */
    fun autoKeyboard(context: Context) = sp(context).getBoolean("autoKeyboard", true)
    fun setAutoKeyboard(context: Context, on: Boolean) =
        sp(context).edit().putBoolean("autoKeyboard", on).apply()

    /** The keyboard to go back to after Snapfield switched away from it; null
    /// when the current keyboard is the user's own choice. Persisted so a
    /// killed process can still restore it (the Snapfield keyboard draws no
    /// keys, so a missed restore would leave the phone without a keyboard). */
    fun restoreIme(context: Context): String? = sp(context).getString("restoreIme", null)
    fun setRestoreIme(context: Context, id: String?) =
        sp(context).edit().apply { if (id == null) remove("restoreIme") else putString("restoreIme", id) }.commit()

    /** PC cursor size on this device: 0 small, 1 medium (default), 2 large. */
    const val CURSOR_SIZES = 3
    /** dp per arrow grid unit for each size (the arrow is 32 units tall:
    /// 24dp / 36dp / 48dp). */
    private val cursorUnitDp = floatArrayOf(0.75f, 1.125f, 1.5f)

    fun cursorSize(context: Context) = sp(context).getInt("cursorSize", 1).coerceIn(0, 2)
    fun setCursorSize(context: Context, size: Int) =
        sp(context).edit().putInt("cursorSize", size.coerceIn(0, 2)).apply()

    /** Pixels per arrow grid unit for the chosen size on this screen. */
    fun cursorUnitPx(context: Context) =
        cursorUnitDp[cursorSize(context)] * context.resources.displayMetrics.density

    /** Keep the screen on the whole time the receiver runs (battery-hungry). */
    fun keepAwakeAlways(context: Context) = sp(context).getBoolean("keepAwakeAlways", false)
    fun setKeepAwakeAlways(context: Context, on: Boolean) =
        sp(context).edit().putBoolean("keepAwakeAlways", on).apply()
}
