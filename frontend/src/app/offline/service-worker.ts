import { registerSW } from 'virtual:pwa-register';

let ready = false;
let update: (reload?: boolean) => Promise<void> = async () => {};
const listeners = new Set<() => void>();

export const updateReady = () => ready;
export const onUpdate = (listener: () => void) => {
  listeners.add(listener);
  return () => void listeners.delete(listener);
};
export const applyUpdate = () => void update(true);

/** Keeps the app on the device. It starts after the page has loaded, so as not to slow down the first visit. */
export const startServiceWorker = () => {
  update = registerSW({
    onNeedRefresh() {
      ready = true;
      listeners.forEach((l) => l());
    },
  });
};
