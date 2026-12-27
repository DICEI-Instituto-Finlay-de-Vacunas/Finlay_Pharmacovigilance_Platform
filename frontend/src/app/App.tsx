import { Suspense, lazy, useEffect, useState, type ReactElement } from 'react';
import { BrowserRouter, Navigate, Outlet, Route, Routes, useNavigate, useParams } from 'react-router-dom';
import { AuthProvider, useAuth, type User } from '@/app/context/AuthContext';
import ProtectedRoute from '@/app/components/ProtectedRoute';
import { Navigation } from '@/app/components/navigation';
import { Footer } from '@/app/components/footer';
import { UpdateNotice } from '@/app/components/update-notice';
import { Loading } from '@/app/ui/kit';
import { START } from '@/app/lib/start';
import HomePage from '@/app/pages/home';

// Each page is loaded when it is needed, so that a family only downloads the form.
const ReportPage = lazy(() => import('@/app/pages/report/report-page'));
const MyReportsPage = lazy(() => import('@/app/pages/my-reports'));
const TutorialPage = lazy(() => import('@/app/pages/tutorial'));
const PaperSheetPage = lazy(() => import('@/app/pages/paper-sheet'));
const NewPasswordPage = lazy(() => import('@/app/pages/new-password'));
const LoginPage = lazy(() => import('@/app/pages/login'));
const ReviewerListPage = lazy(() => import('@/app/pages/staff/reviewer-list'));
const ReviewPage = lazy(() => import('@/app/pages/staff/review'));
const MunicipalPage = lazy(() => import('@/app/pages/staff/municipal'));
const MunicipalReportPage = lazy(() => import('@/app/pages/staff/municipal').then((m) => ({ default: m.MunicipalReportPage })));
const UnassignedPage = lazy(() => import('@/app/pages/staff/unassigned'));
const InformationPage = lazy(() => import('@/app/components/pages/information-page').then((m) => ({ default: m.InformationPage })));
const ActivateAccountPage = lazy(() => import('@/app/components/pages/activate-account-page'));
const ConsultationPage = lazy(() => import('@/app/components/pages/consultation-page'));
const DetailPage = lazy(() => import('@/app/components/pages/detail-page'));
const AdminDashboard = lazy(() => import('@/app/components/pages/admin-dashboard'));
const ManageDoctorsPage = lazy(() => import('@/app/components/pages/manage-doctors-page'));
const SectionManagerDashboard = lazy(() => import('@/app/components/pages/section-manager-dashboard'));
const ManageCatalogPage = lazy(() => import('@/app/components/pages/manage-catalog-page'));
const ManageSectionResponsiblePage = lazy(() => import('@/app/components/pages/manage-section-responsible-page'));
const Toaster = lazy(() => import('@/app/components/ui/sonner').then((m) => ({ default: m.Toaster })));

const only = (role: User['role'], page: ReactElement) => <ProtectedRoute roles={[role]}>{page}</ProtectedRoute>;

function Detail() {
  const { id } = useParams();
  const navigate = useNavigate();
  return <DetailPage reportId={id} onNavigate={() => navigate('/consultation')} />;
}
function Consultation() {
  const navigate = useNavigate();
  return <ConsultationPage onNavigate={(_page: string, id?: string) => navigate(`/detail/${id}`)} />;
}
function Activate() {
  const navigate = useNavigate();
  return <ActivateAccountPage onNavigate={() => navigate('/login')} />;
}

function Layout() {
  const { user } = useAuth();
  return (
    <div className="flex min-h-screen flex-col bg-slate-50 text-slate-900 print:bg-white">
      <a href="#contenido" className="sr-only focus:not-sr-only focus:absolute focus:z-50 focus:bg-white focus:p-3 focus:text-lg">Ir al contenido</a>
      {import.meta.env.VITE_PILOT_NOTICE && (
        <p role="note" data-testid="pilot" className="sticky top-0 z-40 bg-[#7C2D12] px-4 py-2 text-center text-base font-bold text-white sm:text-lg print:static print:py-0 print:text-xs print:border print:border-black print:bg-white print:text-black">{import.meta.env.VITE_PILOT_NOTICE}</p>
      )}
      <Navigation />
      <UpdateNotice />
      <main id="contenido" className="flex-1"><Suspense fallback={<Loading />}><Outlet /></Suspense></main>
      <Footer />
      {user && <Suspense fallback={null}><Toaster /></Suspense>}
    </div>
  );
}

/** A new version was published and a piece of the old one is no longer on the server. */
function useReloadOnMissingPiece() {
  const [asked, setAsked] = useState(false);
  useEffect(() => {
    const onError = (e: Event) => { e.preventDefault(); if (navigator.onLine && !asked) { setAsked(true); location.reload(); } };
    window.addEventListener('vite:preloadError', onError);
    return () => window.removeEventListener('vite:preloadError', onError);
  }, [asked]);
}

export default function App() {
  useReloadOnMissingPiece();
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route element={<Layout />}>
            <Route index element={<HomePage />} />
            <Route path="report" element={<ReportPage key="family" />} />
            <Route path="report/profesional" element={<ReportPage key="professional" mode="professional" />} />
            <Route path="report/hoja" element={<PaperSheetPage />} />
            <Route path="como-se-hace" element={<TutorialPage />} />
            <Route path="track-report" element={<MyReportsPage />} />
            <Route path="information" element={<InformationPage />} />
            <Route path="login" element={<LoginPage />} />
            <Route path="nueva-clave" element={<NewPasswordPage />} />
            <Route path="activate-account" element={<Activate />} />

            <Route path="assigned-reports" element={only('MedicalReviewer', <ReviewerListPage />)} />
            <Route path="assigned-reports/:id" element={only('MedicalReviewer', <ReviewPage />)} />
            <Route path="staff-report" element={only('MedicalReviewer', <ReportPage key="staff" mode="staff" />)} />

            <Route path="manage-reports" element={only('SectionResponsible', <MunicipalPage />)} />
            <Route path="manage-reports/:id" element={only('SectionResponsible', <MunicipalReportPage />)} />
            <Route path="manage-doctors" element={only('SectionResponsible', <ManageDoctorsPage />)} />
            <Route path="section-manager-dashboard" element={only('SectionResponsible', <SectionManagerDashboard />)} />

            <Route path="unassigned-reports" element={only('Admin', <UnassignedPage />)} />
            <Route path="consultation" element={only('Admin', <Consultation />)} />
            <Route path="detail/:id" element={only('Admin', <Detail />)} />
            <Route path="admin-dashboard" element={only('Admin', <AdminDashboard />)} />
            <Route path="manage-catalog" element={only('Admin', <ManageCatalogPage />)} />
            <Route path="manage-section-responsible" element={only('Admin', <ManageSectionResponsiblePage />)} />
            <Route path="dashboard" element={<Start />} />
            <Route path="*" element={<Navigate to="/" replace />} />
          </Route>
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  );
}

function Start() {
  const { user } = useAuth();
  return <Navigate to={user ? START[user.role] : '/'} replace />;
}
