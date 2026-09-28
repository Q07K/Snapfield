import React from 'react';
import { C } from '../../theme.ts';
import { Flat } from './primitives.tsx';
import { DEVICES, Device, type DeviceId } from './devices.tsx';
import { Keyboard, Mouse } from './Gear.tsx';

type PerDevice<T> = Partial<Record<DeviceId, T>>;
export type World = {
  desk?: number;
  rise?: PerDevice<number>;
  on?: PerDevice<number>;
  show?: PerDevice<number>;
  glow?: PerDevice<string>;
  screenBg?: PerDevice<string>;
  screens?: PerDevice<React.ReactNode>;
  mainGear?: { o: number; z: number };
  extraGear?: { o: number; z: number };
  keyGlow?: number;
  pressed?: number[];
  children?: React.ReactNode;
};

const ORDER: DeviceId[] = ['linux', 'main', 'laptop', 'tablet', 'phone'];

/** The shared desk: devices (linux hidden unless shown), the main keyboard+mouse, the extra per-device gear, and extra layers. */
export const DeskWorld: React.FC<World> = w => {
  const mg = w.mainGear ?? { o: 1, z: 0 };
  const eg = w.extraGear ?? { o: 0, z: 0 };
  return (
    <>
      <Flat x={-1010} y={-170} w={2160} h={560} style={{ opacity: w.desk ?? 1, borderRadius: 44, background: `linear-gradient(135deg, ${C.desk}, ${C.deskLow})`, boxShadow: `0 0 0 1.5px ${C.deskEdge}, 0 50px 90px rgba(40,52,90,0.16)` }} />
      {ORDER.map(id => {
        const show = w.show?.[id] ?? (id === 'linux' ? 0 : 1);
        if (show <= 0) return null;
        return (
          <Device key={id} spec={DEVICES[id]} rise={w.rise?.[id] ?? 1} on={w.on?.[id] ?? 0.8} glow={w.glow?.[id]} opacity={show} screenBg={w.screenBg?.[id]}>
            {w.screens?.[id]}
          </Device>
        );
      })}
      {mg.o > 0 && (
        <>
          <Keyboard x={-170} y={120} w={340} h={116} z={1 + mg.z} opacity={mg.o} glow={w.keyGlow ?? 0} pressed={w.pressed} />
          <Mouse x={230} y={150} z={1 + mg.z} opacity={mg.o} />
        </>
      )}
      {eg.o > 0 && (
        <>
          <Mouse x={560} y={222} z={1 + eg.z} opacity={eg.o} />
          <Keyboard x={650} y={52} w={230} h={80} z={1 + eg.z} opacity={eg.o} />
          <Mouse x={902} y={150} z={1 + eg.z} opacity={eg.o} w={52} h={86} />
        </>
      )}
      {w.children}
    </>
  );
};
