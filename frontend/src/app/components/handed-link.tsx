import { useState, type ReactNode } from 'react';
import { Button } from '@/app/components/ui/button';

/** The email may not arrive: a link to activate or recover an account, to hand over in another way. */
export function HandedLink({ label, get, pending, children }: { label: string; get: () => Promise<string>; pending?: boolean; children: ReactNode }) {
  const [link, setLink] = useState('');
  const [error, setError] = useState('');
  return (
    <div className={`mb-4 space-y-2 rounded-lg border-2 p-3 ${pending ? 'border-amber-600 bg-amber-50' : 'border-slate-300'}`}>
      <p>{children}</p>
      {link ? (
        <input readOnly aria-label="Enlace para la cuenta" value={link} onFocus={(e) => e.target.select()} className="w-full rounded border-2 border-slate-500 bg-white p-2" />
      ) : (
        <Button variant="outline" onClick={() => get().then(setLink).catch((e: Error) => setError(e.message))}>{label}</Button>
      )}
      {error && <p role="alert" className="font-semibold text-red-700">{error}</p>}
    </div>
  );
}
