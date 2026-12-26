import { createBrowserRouter } from "react-router";
import { LoginPage } from "../features/auth/LoginPage";
import { NotFoundPage, OverviewPage, WorkspacesPage } from "../features/pages";
import { AppShell } from "./AppShell";

export const router = createBrowserRouter([
  { path: "login", element: <LoginPage /> },
  {
    element: <AppShell />,
    children: [
      { index: true, element: <OverviewPage /> },
      { path: "workspaces", element: <WorkspacesPage /> },
      { path: "*", element: <NotFoundPage /> },
    ],
  },
]);
