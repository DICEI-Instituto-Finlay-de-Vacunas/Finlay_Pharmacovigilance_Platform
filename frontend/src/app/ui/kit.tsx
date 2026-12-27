import { useId, type ButtonHTMLAttributes, type InputHTMLAttributes, type ReactNode, type SelectHTMLAttributes, type TextareaHTMLAttributes } from 'react';
import { formatTime } from '../lib/cuba-time';

// Small set of native controls for the pages that must load fast on a modest phone. Native means
// that the keyboard and the screen reader already work.

type Tone = 'primary' | 'plain' | 'quiet' | 'danger';
const TONES: Record<Tone, string> = {
  primary: 'bg-[#0A4B8F] text-white border-[#0A4B8F] hover:bg-[#083A6F]',
  plain: 'bg-white text-[#0A4B8F] border-[#0A4B8F] hover:bg-[#E8F0F7]',
  quiet: 'bg-transparent text-[#0A4B8F] border-transparent underline underline-offset-4',
  danger: 'bg-white text-[#B91C1C] border-[#B91C1C] hover:bg-red-50',
};

export const buttonClass = (tone: Tone = 'primary') =>
  `inline-flex min-h-12 cursor-pointer items-center justify-center rounded-lg border-2 px-5 py-2 text-lg font-semibold leading-tight disabled:cursor-default disabled:opacity-60 focus-visible:outline-3 focus-visible:outline-offset-2 focus-visible:outline-[#F59E0B] ${TONES[tone]}`;

export function Button({ tone = 'primary', className = '', ...props }: { tone?: Tone } & ButtonHTMLAttributes<HTMLButtonElement>) {
  return <button type="button" className={`${buttonClass(tone)} ${className}`} {...props} />;
}

const FIELD = 'w-full min-h-12 rounded-lg border-2 border-slate-500 bg-white px-3 py-2 text-lg text-slate-900 focus:border-[#0A4B8F] focus:outline-3 focus:outline-[#F59E0B]';

const Wrapper = ({ id, label, hint, error, children }: { id: string; label: ReactNode; hint?: ReactNode; error?: string; children: ReactNode }) => (
  <div className="space-y-1">
    <label htmlFor={id} className="block text-lg font-semibold text-slate-900">{label}</label>
    {hint && <p id={`${id}-hint`} className="text-base text-slate-700">{hint}</p>}
    {children}
    <FieldError id={`${id}-error`} text={error} />
  </div>
);

export const FieldError = ({ id, text }: { id?: string; text?: string }) =>
  text ? <p id={id} role="alert" data-error className="text-base font-semibold text-[#B91C1C]">{text}</p> : null;

interface Common { label: ReactNode; hint?: ReactNode; error?: string }
const describe = (id: string, hint?: ReactNode, error?: string) =>
  [hint && `${id}-hint`, error && `${id}-error`].filter(Boolean).join(' ') || undefined;

export function TextField({ label, hint, error, className = '', ...props }: Common & InputHTMLAttributes<HTMLInputElement>) {
  const id = useId();
  return (
    <Wrapper id={id} {...{ label, hint, error }}>
      <input id={id} className={`${FIELD} ${className}`} aria-invalid={!!error} aria-describedby={describe(id, hint, error)} {...props} />
    </Wrapper>
  );
}

export function TextArea({ label, hint, error, ...props }: Common & TextareaHTMLAttributes<HTMLTextAreaElement>) {
  const id = useId();
  return (
    <Wrapper id={id} {...{ label, hint, error }}>
      <textarea id={id} rows={3} className={FIELD} aria-invalid={!!error} aria-describedby={describe(id, hint, error)} {...props} />
    </Wrapper>
  );
}

export function SelectField({ label, hint, error, children, ...props }: Common & SelectHTMLAttributes<HTMLSelectElement>) {
  const id = useId();
  return (
    <Wrapper id={id} {...{ label, hint, error }}>
      <select id={id} className={FIELD} aria-invalid={!!error} aria-describedby={describe(id, hint, error)} {...props}>{children}</select>
    </Wrapper>
  );
}

export interface Option { value: string; label: ReactNode }

/** Big buttons that are really radio buttons or check boxes. */
export function Choices({ legend, hint, options, value, onChange, multiple, error, columns = 2 }: {
  legend: ReactNode; hint?: ReactNode; options: Option[]; value: string | string[] | null; error?: string; columns?: 1 | 2 | 3;
  onChange: (value: string) => void; multiple?: boolean;
}) {
  const id = useId();
  const chosen = (v: string) => (Array.isArray(value) ? value.includes(v) : value === v);
  return (
    <fieldset className="space-y-2" aria-describedby={describe(id, hint, error)}>
      <legend className="text-lg font-semibold text-slate-900">{legend}</legend>
      {hint && <p id={`${id}-hint`} className="text-base text-slate-700">{hint}</p>}
      <div className={`grid gap-2 ${{ 1: 'grid-cols-1', 2: 'grid-cols-1 min-[340px]:grid-cols-2', 3: 'grid-cols-1 min-[340px]:grid-cols-3' }[columns]}`}>
        {options.map((o) => (
          <label key={o.value} className="flex min-h-12 cursor-pointer items-center gap-3 rounded-lg border-2 border-slate-500 bg-white px-3 py-2 text-lg leading-tight text-slate-900 has-checked:border-[#0A4B8F] has-checked:bg-[#E8F0F7] has-checked:font-semibold has-focus-visible:outline-3 has-focus-visible:outline-[#F59E0B]">
            <input type={multiple ? 'checkbox' : 'radio'} name={id} value={o.value} checked={chosen(o.value)} onChange={() => onChange(o.value)} className="size-5 shrink-0 accent-[#0A4B8F]" />
            <span>{o.label}</span>
          </label>
        ))}
      </div>
      <FieldError id={`${id}-error`} text={error} />
    </fieldset>
  );
}

export function Notice({ tone = 'info', title, children, ...rest }: { tone?: 'info' | 'warning' | 'danger' | 'success'; title?: ReactNode; children?: ReactNode; role?: string }) {
  const color = {
    info: 'border-[#0A4B8F] bg-[#E8F0F7]', warning: 'border-[#B45309] bg-amber-50',
    danger: 'border-[#B91C1C] bg-red-50', success: 'border-[#1F5329] bg-[#E8F5EB]',
  }[tone];
  return (
    <div className={`rounded-lg border-l-8 p-4 text-lg text-slate-900 ${color}`} {...rest}>
      {title && <p className="font-bold">{title}</p>}
      {children}
    </div>
  );
}

/** The server is overloaded and asked this phone to wait. */
export const BusyNotice = ({ until }: { until: number }) => (
  <Notice tone="warning" title="Hay mucha gente enviando a la vez">
    <p>Su reporte está guardado y no se pierde. Se enviará solo después de las {formatTime(until)}, con esta página abierta o cuando la vuelva a abrir.</p>
  </Notice>
);

export const Page = ({ children, wide }: { children: ReactNode; wide?: boolean }) => (
  <div className={`mx-auto w-full px-4 py-6 ${wide ? 'max-w-5xl' : 'max-w-xl'}`}>{children}</div>
);

export const Loading = ({ text = 'Cargando…' }: { text?: string }) => <p role="status" className="p-8 text-center text-lg text-slate-700">{text}</p>;
