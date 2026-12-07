package com.snapfield.receiver.input

import android.content.Context
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.Paint
import android.graphics.Path
import android.view.View
import kotlin.math.ceil

/**
 * The PC cursor, drawn as an arrow overlay on top of everything.
 *
 * The arrow is designed on a 24×32 unit grid and drawn at [unitPx] pixels per
 * unit. It used to be drawn in raw pixels, which made it ~10dp tall on a 3×
 * density phone — smaller than Android's own mouse pointer.
 */
class CursorOverlay(context: Context, unitPx: Float) : View(context) {

    companion object {
        private const val GRID_W = 24f
        private const val GRID_H = 32f

        /** Where the arrow's tip sits on the grid: the window is offset by
        /// this much so the tip, not the window corner, is on the tap point. */
        const val TIP = 2f

        fun widthPx(unitPx: Float) = ceil(GRID_W * unitPx).toInt()
        fun heightPx(unitPx: Float) = ceil(GRID_H * unitPx).toInt()
    }

    var unitPx: Float = unitPx
        set(value) { field = value; invalidate() }

    private val fill = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        color = Color.WHITE
        style = Paint.Style.FILL
    }
    private val outline = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        color = Color.BLACK
        style = Paint.Style.STROKE
        strokeJoin = Paint.Join.ROUND
        strokeWidth = 2.5f // in grid units, scaled with the arrow
    }
    private val arrow = Path().apply {
        // Classic pointer silhouette, tip at (TIP, TIP).
        moveTo(TIP, TIP)
        lineTo(2f, 26f)
        lineTo(9f, 20f)
        lineTo(14f, 30f)
        lineTo(18f, 28f)
        lineTo(13f, 18f)
        lineTo(21f, 17f)
        close()
    }

    override fun onDraw(canvas: Canvas) {
        canvas.save()
        canvas.scale(unitPx, unitPx)
        canvas.drawPath(arrow, outline)
        canvas.drawPath(arrow, fill)
        canvas.restore()
    }
}
