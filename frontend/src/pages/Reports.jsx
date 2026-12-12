import { useState, useEffect } from "react";
import { getBranches, getCollection, getDueReport } from "../api";

export default function Reports() {
  const [branches, setBranches] = useState([]);
  const [branchId, setBranchId] = useState(
    localStorage.getItem("branchId") || "",
  );
  const [date, setDate] = useState(new Date().toISOString().slice(0, 10));
  const [collection, setCollection] = useState(null);
  const [due, setDue] = useState([]);

  useEffect(() => {
    getBranches()
      .then((r) => setBranches(r.data))
      .catch(() => {});
  }, []);

  const load = async () => {
    if (!branchId) return;
    localStorage.setItem("branchId", branchId);
    const c = await getCollection(branchId, date);
    setCollection(c.data);
    const d = await getDueReport(branchId);
    setDue(d.data);
  };

  // Auto-load when branch changes, so user doesn't have to click Load first time
  useEffect(() => {
    getBranches()
      .then((r) => setBranches(r.data))
      .catch(() => {});
  }, []);

  return (
    <div className="space-y-6 max-w-3xl">
      <h1 className="text-2xl font-bold">Reports</h1>
      <div className="bg-white p-4 rounded shadow flex gap-2">
        <select
          value={branchId}
          onChange={(e) => setBranchId(e.target.value)}
          className="border rounded px-3 py-2"
        >
          <option value="">Select Branch</option>
          {branches.map((b) => (
            <option key={b.id} value={b.id}>
              {b.name}
            </option>
          ))}
        </select>
        <input
          type="date"
          value={date}
          onChange={(e) => setDate(e.target.value)}
          className="border rounded px-3 py-2"
        />
        <button
          onClick={load}
          className="bg-blue-600 hover:bg-blue-700 hover:shadow-md active:scale-95 transition-all duration-150 cursor-pointer text-white px-4 py-2 rounded"
        >
          Load
        </button>
      </div>

      {collection && (
        <div className="bg-white p-4 rounded shadow">
          <h2 className="font-bold">Daily Collection — {collection.date}</h2>
          <p>
            Payments: <b>{collection.totalPayments} Tk</b> (
            {collection.paymentCount})
          </p>
          <p>
            Reversed: <b>{collection.totalReversed} Tk</b> (
            {collection.reversalCount})
          </p>
          <p className="text-lg">
            Net Collection: <b>{collection.netCollection} Tk</b>
          </p>
          <p className="text-sm text-gray-500">
            Net = Payments that day − Reversals that day (Dhaka day)
          </p>
        </div>
      )}

      <div className="bg-white p-4 rounded shadow">
        <h2 className="font-bold mb-2">Due Report</h2>
        {due.map((s) => (
          <div
            key={s.id}
            className="flex justify-between border-b py-1 text-sm"
          >
            <span>
              {s.studentName ?? s.StudentName ?? s.name} —{" "}
              {s.programName ?? "-"} — {(s.courses || []).join(", ")}
            </span>
            <span>
              Payable {s.totalPayable ?? s.TotalPayable} — Paid{" "}
              {s.paid ?? s.Paid} — <b>Due {s.due ?? s.Due}</b>
            </span>
          </div>
        ))}
        {due.length === 0 && (
          <p className="text-sm text-gray-500">
            No dues — all students paid, or click Load.
          </p>
        )}
      </div>
    </div>
  );
}
