import { useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { getCaptchaToken } from '../services/captcha';
import { authService } from '../services/auth.service';
import { Button, Notice, Page, TextField } from '../ui/kit';

export const PASSWORD_HINT = 'Diez letras o más, con alguna mayúscula, un número y un signo. Sirve una frase: «Mi perro corre 9 veces.»';

/** Without a link, it asks for one. With the link that arrived by email or that somebody handed over, it sets the password. */
export default function NewPasswordPage() {
  const [query] = useSearchParams();
  const [email, token] = [query.get('email') ?? '', query.get('token') ?? ''];
  const [values, setValues] = useState({ email, password: '', repeat: '' });
  const [error, setError] = useState('');
  const [state, setState] = useState<'writing' | 'busy' | 'asked' | 'done'>('writing');
  const withLink = !!(email && token);
  const change = (name: keyof typeof values) => (e: { target: { value: string } }) => setValues({ ...values, [name]: e.target.value });

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    if (withLink && values.password !== values.repeat) return setError('Las dos contraseñas no son iguales.');
    setState('busy');
    setError('');
    try {
      if (withLink) await authService.resetPassword({ email, token, password: values.password });
      else await authService.forgotPassword(values.email.trim(), await getCaptchaToken());
      setState(withLink ? 'done' : 'asked');
    } catch (err) {
      setError((err as Error).message);
      setState('writing');
    }
  };

  return (
    <Page>
      <div className="space-y-5">
        <h1 className="text-3xl font-bold text-[#0A4B8F]">Poner otra contraseña</h1>
        <div aria-live="polite">
          {state === 'done' && <Notice tone="success" title="Listo. Ya puede entrar con la contraseña nueva."><p>Si tenía la sesión abierta en otro equipo, allí se cerró.</p></Notice>}
          {state === 'asked' && (
            <Notice title="Si ese correo tiene cuenta, le llegará un enlace.">
              <p>Vale 24 horas. Si no llega, pídale el enlace a su jefe municipal o al administrador: se lo puede dar en persona o por teléfono.</p>
            </Notice>
          )}
        </div>
        {(state === 'writing' || state === 'busy') && (
          <form className="space-y-5" onSubmit={submit}>
            {error && <Notice tone="danger" role="alert">{error}</Notice>}
            {withLink ? (
              <>
                <p className="text-lg">Cuenta: <strong className="break-all">{email}</strong></p>
                <TextField label="Contraseña nueva" hint={PASSWORD_HINT} type="password" autoComplete="new-password" required minLength={10} maxLength={128} value={values.password} onChange={change('password')} />
                <TextField label="Escríbala otra vez" type="password" autoComplete="new-password" required value={values.repeat} onChange={change('repeat')} />
              </>
            ) : (
              <TextField label="Su correo de trabajo" type="email" autoComplete="username" required maxLength={256} value={values.email} onChange={change('email')} />
            )}
            <div id="captcha" />
            <Button type="submit" className="w-full" disabled={state === 'busy'}>{withLink ? 'Guardar la contraseña' : 'Pedir el enlace'}</Button>
          </form>
        )}
        <Link to="/login" className="inline-flex min-h-12 items-center text-lg text-[#0A4B8F] underline">Ir a la página de entrar</Link>
      </div>
    </Page>
  );
}
