import { Link } from "react-router-dom";

export default function Dashboard() {
  const cards = [
    {
      to: "/enroll",
      title: "Enroll Student",
      desc: "Add a new student, pick program & courses",
      color: "bg-blue-600 hover:bg-blue-700",
      icon: "＋",
    },
    {
      to: "/students",
      title: "Students",
      desc: "Search by name / mobile, see payable & due",
      color: "bg-emerald-600 hover:bg-emerald-700",
      icon: "◉",
    },
    {
      to: "/payment",
      title: "Take Payment",
      desc: "Collect fee, print receipt, reverse if needed",
      color: "bg-amber-500 hover:bg-amber-600",
      icon: "₨",
    },
    {
      to: "/reports",
      title: "Reports",
      desc: "Daily collection & due report by branch",
      color: "bg-violet-600 hover:bg-violet-700",
      icon: "▦",
    },
    {
      to: "/invoice",
      title: "Invoice",
      desc: "View & print student invoice",
      color: "bg-slate-700 hover:bg-slate-800",
      icon: "▤",
    },
  ];

  return (
    <div>
      <div className="bg-white p-6 rounded shadow mb-6">
        <h1 className="text-2xl font-bold">Fee Ledger</h1>
        <p className="text-sm text-gray-500 mt-1">
          Onnorokom Projukti — Student Fee & Due Ledger
        </p>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
        {cards.map((c) => (
          <Link
            key={c.to}
            to={c.to}
            className="bg-white rounded shadow p-5 hover:shadow-lg transition block"
          >
            <div
              className={`w-11 h-11 rounded-full text-white flex items-center justify-center text-xl font-bold mb-3 ${c.color}`}
            >
              {c.icon}
            </div>
            <h2 className="font-bold text-lg">{c.title}</h2>
            <p className="text-sm text-gray-500 mt-1">{c.desc}</p>
            <span className="text-sm font-medium text-blue-600 mt-3 inline-block">
              Open →
            </span>
          </Link>
        ))}
      </div>
    </div>
  );
}
