import { useEffect, useState } from 'react';
import { deleteDraft, loadDraft, saveDraft } from '../../offline/drafts';
import { discard } from '../../offline/outbox';
import { rememberedUser } from '../../services/session';
import { Loading } from '../../ui/kit';
import { ReportForm, ResumeDraft, draftKey } from './form';
import { isEmpty, newDraft, type Mode, type ReportDraft } from './model';
import { ReportResult } from './result';

type View = { name: 'loading' } | { name: 'resume'; draft: ReportDraft; savedAt: number } | { name: 'form'; draft: ReportDraft } | { name: 'result'; draft: ReportDraft };

export default function ReportPage({ mode = 'family' }: { mode?: Mode }) {
  const owner = mode === 'staff' ? rememberedUser()?.id : undefined;
  const key = draftKey(mode, owner);
  const [view, setView] = useState<View>({ name: 'loading' });

  useEffect(() => {
    setView({ name: 'loading' });
    void loadDraft<ReportDraft>(key).then((stored) =>
      setView(stored && !isEmpty(stored.value) ? { name: 'resume', draft: stored.value, savedAt: stored.savedAt } : { name: 'form', draft: newDraft() }),
    );
  }, [key]);

  const restart = async () => {
    await deleteDraft(key);
    setView({ name: 'form', draft: newDraft() });
    window.scrollTo(0, 0);
  };

  switch (view.name) {
    case 'loading':
      return <Loading />;
    case 'resume':
      return <ResumeDraft savedAt={view.savedAt} onResume={() => setView({ name: 'form', draft: view.draft })} onRestart={restart} />;
    case 'form':
      return (
        <ReportForm key={view.draft.id} mode={mode} owner={owner} initial={view.draft}
          onSent={(draft) => { setView({ name: 'result', draft }); window.scrollTo(0, 0); }} />
      );
    case 'result':
      return (
        <ReportResult draft={view.draft} draftId={key} mode={mode} onAnother={restart}
          onCorrect={async () => {
            const draft = { ...view.draft, screen: 1 };
            await saveDraft(key, draft);
            await discard(draft.id);
            setView({ name: 'form', draft });
          }} />
      );
  }
}
