import { createRoot } from 'react-dom/client';
import App from './app/App.tsx';
import { removeExpired } from './app/offline/drafts';
import { startOutbox } from './app/offline/outbox';
import { startServiceWorker } from './app/offline/service-worker';
import './styles/index.css';

createRoot(document.getElementById('root')!).render(<App />);

void removeExpired();
void startOutbox();
if (document.readyState === 'complete') startServiceWorker();
else window.addEventListener('load', startServiceWorker, { once: true });
