// Layout.jsx - The shell every page lives inside.
// Sidebar on left, TopBar on top, page content in middle.

import { Link, useLocation } from "react-router-dom";

export default function Layout({ children }) {
  const location = useLocation();

  // Menu items - same order as spec flow: Enroll -> Pay -> Reports
  const menu = [
    { path: "/", label: "Dashboard" },
    { path: "/enroll", label: "Enroll Student" },
    { path: "/students", label: "Students" },
    { path: "/payment", label: "Take Payment" },
    { path: "/reports", label: "Reports" },
    { path: "/invoice", label: "Invoice" },
    { path: "/admin", label: "Admin / Setup" },
  ];

  return (
    <div className="flex min-h-screen bg-gray-100">
      {/* Sidebar */}
      <aside className="w-64 bg-slate-900 text-white p-4">
        <h1 className="text-xl font-bold mb-6">Fee Ledger</h1>
        <nav className="space-y-2">
          {menu.map((item) => (
            <Link
              key={item.path}
              to={item.path}
              className={`block px-4 py-2 rounded ${
                location.pathname === item.path
                  ? "bg-blue-600"
                  : "hover:bg-slate-700"
              }`}
            >
              {item.label}
            </Link>
          ))}
        </nav>
      </aside>

      {/* Main area */}
      <div className="flex-1">
        {/* TopBar - title only, no branch selector */}
        <header className="bg-white shadow px-6 py-4 flex justify-between items-center">
          <h2 className="text-lg font-semibold">Onnorokom Projukti</h2>
        </header>

        {/* Page content goes here */}
        <main className="p-6">{children}</main>
      </div>
    </div>
  );
}
