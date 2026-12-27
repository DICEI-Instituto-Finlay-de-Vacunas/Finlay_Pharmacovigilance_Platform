import type { WidgetHandle } from '@friendlycaptcha/sdk';

const SITE_KEY: string | undefined = import.meta.env.VITE_FRIENDLYCAPTCHA_SITE_KEY;
const WAIT = 12_000;

/**
 * Solves the captcha at the moment of sending, never while filling in the form. Returns null when
 * there is no captcha service or it does not answer in time: the server then applies other limits,
 * so nobody is left without reporting because of it.
 */
export const getCaptchaToken = async (): Promise<string | null> => {
  if (!SITE_KEY) return null;

  let widget: WidgetHandle | undefined;
  const holder = document.createElement('div');
  (document.getElementById('captcha') ?? document.body).appendChild(holder);

  try {
    return await Promise.race([
      new Promise<null>((resolve) => setTimeout(() => resolve(null), WAIT)),
      (async () => {
        const { FriendlyCaptchaSDK } = await import('@friendlycaptcha/sdk');
        return new Promise<string | null>((resolve) => {
          holder.addEventListener('frc:widget.complete', (e) => resolve((e as CustomEvent).detail?.response ?? null));
          holder.addEventListener('frc:widget.error', () => resolve(null));
          widget = new FriendlyCaptchaSDK().createWidget({ element: holder, sitekey: SITE_KEY, language: 'es', startMode: 'auto', formFieldName: null });
        });
      })(),
    ]);
  } catch {
    return null;
  } finally {
    widget?.destroy();
    holder.remove();
  }
};
