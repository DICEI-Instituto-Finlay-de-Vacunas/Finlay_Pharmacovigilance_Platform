import { useSyncExternalStore } from 'react';
import { applyUpdate, onUpdate, updateReady } from '@/app/offline/service-worker';

/** A new version waits until the person wants it: it never interrupts whoever is writing. */
export function UpdateNotice() {
  const ready = useSyncExternalStore(onUpdate, updateReady);
  if (!ready) return null;
  return (
    <div role="status" className="bg-[#E8F0F7] px-4 py-2 text-lg print:hidden">
      <div className="mx-auto flex max-w-5xl flex-wrap items-center gap-x-4">
        <span>Hay una versión nueva. Lo que está escribiendo no se pierde.</span>
        <button type="button" className="min-h-11 font-semibold text-[#0A4B8F] underline" onClick={applyUpdate}>Actualizar</button>
      </div>
    </div>
  );
}
