import { useState } from "react";
import { getStudents, getInvoice } from "../api";

export default function Invoice() {
  const [query, setQuery] = useState("");
  const [matches, setMatches] = useState([]);
  const [student, setStudent] = useState(null);

  const loadFull = async (id) => {
    const s = await getInvoice(id).catch(() => null);
    if (s?.data) {
      setStudent(s.data);
      setMatches([]);
    }
  };

  const search = async (q) => {
    const text = q !== undefined ? q : query;
    setQuery(text);
    if (!text.trim()) {
      setMatches([]);
      return;
    }
    // If it's a number, try ID first — fast path, full invoice in 1 call
    if (/^\d+$/.test(text.trim())) {
      await loadFull(text.trim());
      return;
    }
    // Otherwise search by name / mobile — list is summary only, no payments
    const res = await getStudents(undefined, text).catch(() => null);
    const list = res?.data || [];
    setMatches(list);
    // If exactly 1 match, load its full invoice straight away
    if (list.length === 1) {
      await loadFull(list[0].id);
    } else {
      setStudent(null);
    }
  };

  const pick = async (id) => {
    await loadFull(id);
  };

  const payments = student ? student.payments || student.Payments || [] : [];
  const courses = student ? student.courses || student.Courses || [] : [];
  const paid = student ? (student.paid ?? student.Paid ?? 0) : 0;
  const due = student ? (student.due ?? student.Due ?? 0) : 0;

  return (
    <div className="space-y-4 max-w-2xl">
      <h1 className="text-2xl font-bold">Invoice</h1>
      <div className="flex gap-2">
        <input
          value={query}
          onChange={(e) => search(e.target.value)}
          onKeyDown={(e) => {
            if (e.key === "Enter") search();
          }}
          placeholder="Search by name, mobile, or ID — e.g. Abdur"
          className="border rounded px-3 py-2 flex-1"
        />
        <button
          onClick={() => search()}
          className="bg-blue-600 hover:bg-blue-700 hover:shadow-md active:scale-95 transition-all duration-150 cursor-pointer text-white px-4 py-2 rounded"
        >
          Load
        </button>
        <button
          onClick={() => window.print()}
          className="bg-gray-800 hover:bg-black hover:shadow-md active:scale-95 transition-all duration-150 cursor-pointer text-white px-4 py-2 rounded"
        >
          Print
        </button>
      </div>

      {/* Matches — shows when name matches 2+ students */}
      {matches.length > 1 && (
        <div className="bg-white rounded shadow divide-y">
          {matches.map((m) => (
            <button
              key={m.id}
              onClick={() => pick(m.id)}
              className="w-full text-left px-4 py-2 hover:bg-gray-50 cursor-pointer text-sm"
            >
              {m.studentName ?? m.StudentName ?? m.name} — ID {m.id} —{" "}
              {m.mobile} — Due {m.due ?? m.Due} Tk
            </button>
          ))}
        </div>
      )}

      {student && (
        <div className="bg-white p-6 rounded shadow">
          <h2 className="text-xl font-bold">Fee Invoice</h2>
          <p>
            Student:{" "}
            <b>{student.studentName ?? student.StudentName ?? student.name}</b>{" "}
            (ID {student.id})
          </p>
          <p>Mobile: {student.mobile}</p>
          <p>Program: {student.programName ?? "-"}</p>
          <hr className="my-3" />
          <h3 className="font-bold">Courses (snapshot fee at enrollment)</h3>
          {courses.map((c, i) => (
            <div key={i} className="flex justify-between text-sm py-1">
              <span>{c.courseName ?? c.CourseName}</span>
              <span>{c.snapshotFee ?? c.SnapshotFee} Tk</span>
            </div>
          ))}
          <p className="text-sm text-gray-500">
            Discount: {student.discountPercent ?? student.DiscountPercent}% —
            snapshot, never changes
          </p>
          <hr className="my-3" />
          <p>
            Total Payable:{" "}
            <b>{student.totalPayable ?? student.TotalPayable} Tk</b>
          </p>
          <p>
            Paid: <b>{paid} Tk</b>
          </p>
          <p>
            Due: <b>{due} Tk</b>
          </p>
          <hr className="my-3" />
          <h3 className="font-bold">Payments</h3>
          {payments.map((p) => (
            <div key={p.id} className="flex justify-between text-sm py-1">
              <span>
                {p.receiptNumber ?? p.ReceiptNumber}{" "}
                {(p.isReversed ?? p.IsReversed) ? "(REVERSED)" : ""}
                {(p.reversalReason ?? p.ReversalReason)
                  ? ` — ${p.reversalReason ?? p.ReversalReason}`
                  : ""}
              </span>
              <span>{p.amount ?? p.Amount} Tk</span>
            </div>
          ))}
          {payments.length === 0 && <p className="text-sm">No payments yet.</p>}
        </div>
      )}
    </div>
  );
}
