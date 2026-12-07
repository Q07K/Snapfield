package com.snapfield.receiver.net

import android.os.SystemClock
import java.security.MessageDigest

/**
 * Keeps clipboard sync from feeding itself (GitHub #6): with Windows Phone
 * Link's clipboard sync also on, whatever Snapfield delivered came straight
 * back as a "new" copy and went out again, forever.
 *
 * Everything this end sent or applied is remembered for [windowMs]; the same
 * content again inside that window is an echo — not sent, and not written to
 * the clipboard either (the write alone wakes the other sync up). Bounded, so
 * copying the same thing again later still goes through.
 *
 * Mirrors `Snapfield.Core.Net.ClipboardEcho` on the desktop; the tests there
 * cover the rules.
 */
class ClipboardEcho(
    private val windowMs: Long = 15_000,
    private val now: () -> Long = { SystemClock.elapsedRealtime() },
) {
    private val recent = ArrayList<Pair<String, Long>>()

    /** A local change is about to go out: true = send (now remembered), false = echo. */
    @Synchronized fun shouldSend(key: String): Boolean = claim(key)

    /** Content from the PC: true = write it (now remembered), false = we just had it. */
    @Synchronized fun shouldApply(key: String): Boolean = claim(key)

    /** Remember content sent by other means (PrtSc capture). */
    @Synchronized fun note(key: String) { val t = now(); prune(t); remember(key, t) }

    private fun claim(key: String): Boolean {
        val t = now()
        prune(t)
        if (recent.any { it.first == key }) return false
        remember(key, t)
        return true
    }

    private fun remember(key: String, t: Long) {
        recent.removeAll { it.first == key }
        recent.add(key to t)
        if (recent.size > CAPACITY) recent.removeAt(0)
    }

    private fun prune(t: Long) { recent.removeAll { t - it.second > windowMs } }

    companion object {
        private const val CAPACITY = 16
        fun textKey(text: String) = "t:" + sha256(text.toByteArray(Charsets.UTF_8))
        fun bytesKey(data: ByteArray) = "b:" + sha256(data)
        private fun sha256(b: ByteArray) =
            MessageDigest.getInstance("SHA-256").digest(b).joinToString("") { "%02x".format(it) }
    }
}
