import { useState, type FormEvent } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { getCaptchaToken } from '../services/captcha';
import { Unreachable } from '../services/http';
import { START } from '../lib/start';
import { Button, Notice, Page, TextField } from '../ui/kit';

export default function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const from = (useLocation().state as { from?: string } | null)?.from;
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError('');
    try {
      const user = await login(email.trim(), password, await getCaptchaToken());
      navigate(from ?? START[user.role], { replace: true });
    } catch (err) {
      const message = (err as Error).message;
      setError(
        err instanceof Unreachable ? 'No hay conexión con el servidor. Pruebe otra vez en un momento.'
          : message.includes('invalid credentials') ? 'El correo o la contraseña no son correctos.'
          : message.includes('not been activated') ? 'Todavía no ha activado su cuenta. Use el enlace que le enviaron o pídaselo a su jefe municipal.'
          : message,
      );
      setBusy(false);
    }
  };

  return (
    <Page>
      <form className="space-y-5" onSubmit={submit}>
        <h1 className="text-3xl font-bold text-[#0A4B8F]">Entrar</h1>
        <p className="text-lg">Solo para médicos, jefes municipales y administradores. Para contar lo que pasó con una vacuna no hace falta cuenta.</p>
        {error && <Notice tone="danger" role="alert">{error}</Notice>}
        <TextField label="Correo" type="email" autoComplete="username" required value={email} onChange={(e) => setEmail(e.target.value)} />
        <TextField label="Contraseña" type="password" autoComplete="current-password" required value={password} onChange={(e) => setPassword(e.target.value)} />
        <div id="captcha" />
        <Button type="submit" className="w-full" disabled={busy}>{busy ? 'Entrando…' : 'Entrar'}</Button>
      </form>
    </Page>
  );
}
