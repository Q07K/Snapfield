import React from 'react';
import { ORIGIN_Y, PERSPECTIVE, type Cam } from '../../project.ts';

/** 3D desk space. Children use desk coordinates (x right, y toward the viewer, z up). project() mirrors this transform. */
export const IsoStage: React.FC<{ cam: Cam; style?: React.CSSProperties; children: React.ReactNode }> = ({ cam, style, children }) => (
  <div style={{ position: 'absolute', left: cam.cx, top: cam.cy, width: 0, height: 0, perspective: PERSPECTIVE, perspectiveOrigin: `0px ${ORIGIN_Y}px`, ...style }}>
    <div style={{ position: 'absolute', left: 0, top: 0, transformStyle: 'preserve-3d', transform: `scale3d(${cam.zoom}, ${cam.zoom}, ${cam.zoom}) rotateX(${cam.tilt}deg) rotateZ(${cam.spin}deg) translate3d(${-cam.fx}px, ${-cam.fy}px, 0px)` }}>
      {children}
    </div>
  </div>
);
