import { lazy } from 'react';
import { Route, Routes } from 'react-router';

import { NotFoundState } from '@/components/layout/PageError';
import { RootLayout } from '@/components/layout/RootLayout';
import { RequireWorldEditor, WorldLayout } from '@/features/worlds/WorldLayout';
import { LoginPage, RegisterPage, TwoFactorPage } from '@/pages/AuthPages';
import { ExplorePage } from '@/pages/ExplorePage';
import { HomePage } from '@/pages/HomePage';
import { MyWorldsPage } from '@/pages/MyWorldsPage';
import { NotFoundPage } from '@/pages/NotFoundPage';
import { WorldHomePage } from '@/pages/WorldHomePage';
import { WorldNewPage } from '@/pages/WorldNewPage';
import { WorldSettingsPage } from '@/pages/WorldSettingsPage';

import { GuestOnly, RequireAuth, RequireRole } from './guards';

// Heavier pages load on demand, so the first visit stays small: the article pages bring the
// Tiptap editor, the graph brings React Flow, security brings the QR code. The layouts wrap their
// <Outlet /> in <Suspense>, which shows a spinner meanwhile.
const ArticlePage = lazy(() =>
  import('@/pages/ArticlePage').then((m) => ({ default: m.ArticlePage })),
);
const NewArticlePage = lazy(() =>
  import('@/pages/ArticleEditorPage').then((m) => ({ default: m.NewArticlePage })),
);
const EditArticlePage = lazy(() =>
  import('@/pages/ArticleEditorPage').then((m) => ({ default: m.EditArticlePage })),
);
const WorldGraphPage = lazy(() =>
  import('@/pages/WorldGraphPage').then((m) => ({ default: m.WorldGraphPage })),
);
const AdminUsersPage = lazy(() =>
  import('@/pages/AdminUsersPage').then((m) => ({ default: m.AdminUsersPage })),
);
const SecuritySettingsPage = lazy(() =>
  import('@/pages/SecuritySettingsPage').then((m) => ({ default: m.SecuritySettingsPage })),
);
// The style guide is a dev tool.
const StyleguidePage = lazy(() => import('@/styleguide/StyleguidePage'));

export function AppRoutes() {
  return (
    <Routes>
      {/* Pages that open with the night sky: the header blends into it. */}
      <Route element={<RootLayout sceneTop />}>
        <Route index element={<HomePage />} />
      </Route>

      {/* Auth pages are one full-height scene, so the footer skips its own mountains. */}
      <Route element={<RootLayout sceneTop sceneBottom />}>
        <Route element={<GuestOnly />}>
          <Route path="login" element={<LoginPage />} />
          <Route path="login/2fa" element={<TwoFactorPage />} />
          <Route path="register" element={<RegisterPage />} />
        </Route>
      </Route>

      <Route element={<RootLayout />}>
        <Route path="explore" element={<ExplorePage />} />

        {/* Signed-in members */}
        <Route element={<RequireAuth />}>
          <Route path="me" element={<MyWorldsPage />} />
          <Route path="worlds/new" element={<WorldNewPage />} />
          <Route path="settings/security" element={<SecuritySettingsPage />} />
        </Route>

        {/* Admins (members get the 404 page, the same as the API's "not for you") */}
        <Route element={<RequireRole allow="Admin" forbidden={<NotFoundState />} />}>
          <Route path="admin/users" element={<AdminUsersPage />} />
        </Route>

        {/* A world: loaded once, tinted with its colour, with its own navigation. */}
        <Route path="worlds/:worldId" element={<WorldLayout />}>
          <Route index element={<WorldHomePage />} />
          <Route path="graph" element={<WorldGraphPage />} />
          <Route path="articles/:articleId" element={<ArticlePage />} />
          {/* Owner or admin only (guests log in first, other members see "no access"). */}
          <Route element={<RequireWorldEditor />}>
            <Route path="settings" element={<WorldSettingsPage />} />
            <Route path="articles/new" element={<NewArticlePage />} />
            <Route path="articles/:articleId/edit" element={<EditArticlePage />} />
          </Route>
        </Route>

        {/* Dev tool: not linked from any menu, reachable by URL. */}
        <Route path="styleguide" element={<StyleguidePage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  );
}
