import { useState, useEffect } from "react";
import { getStudents, getInvoice, getBranches } from "../api";

export default function Invoice() {
  const [query, setQuery] = useState("");
  const [matches, setMatches] = useState([]);
  const [student, setStudent] = useState(null);
  const [branches, setBranches] = useState([]);

  // Load branches once — for name + code lookup everywhere
  useEffect(() => {
    getBranches()
      .then((r) => setBranches(r.data || []))
      .catch(() => setBranches([]));
  }, []);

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

  // --- Branch helpers ---
  // Backend may send branchId / BranchId / branchName / BranchName / branchCode / BranchCode
  // If it sends only branchId, we look up name+code from /branches
  const studentBranchId =
    student?.branchId ?? student?.BranchId ?? student?.branch_id;
  const studentBranchNameFromApi =
    student?.branchName ?? student?.BranchName ?? null;
  const studentBranchCodeFromApi =
    student?.branchCode ?? student?.BranchCode ?? null;
  const branchObj = branches.find(
    (b) => String(b.id) === String(studentBranchId),
  );
  const branchDisplay = studentBranchNameFromApi
    ? `${studentBranchNameFromApi}${studentBranchCodeFromApi ? ` (${studentBranchCodeFromApi})` : ""}`
    : branchObj
      ? `${branchObj.name} (${branchObj.code})`
      : studentBranchId
        ? `Branch ${studentBranchId}`
        : "-";
  const branchCodeDisplay =
    studentBranchCodeFromApi ||
    branchObj?.code ||
    (studentBranchId ? "-" : "-");

  // Branch for a single match row in search results
  const matchBranch = (m) => {
    const id = m.branchId ?? m.BranchId;
    const name = m.branchName ?? m.BranchName;
    const code = m.branchCode ?? m.BranchCode;
    if (name) return `${name}${code ? ` (${code})` : ""}`;
    const b = branches.find((x) => String(x.id) === String(id));
    return b ? `${b.name} (${b.code})` : id ? `Branch ${id}` : "-";
  };

  // Branch code from a receipt like 001-0000010 -> 001
  const codeFromReceipt = (receipt) => {
    if (!receipt) return "-";
    const parts = String(receipt).split("-");
    return parts[0] || "-";
  };
  const nameFromReceiptCode = (receipt) => {
    const code = codeFromReceipt(receipt);
    const b = branches.find((x) => String(x.code) === String(code));
    return b ? `${b.name} (${b.code})` : `Code ${code}`;
  };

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
              {m.mobile} — Branch: {matchBranch(m)} — Due {m.due ?? m.Due} Tk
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
          {/* NEW — Branch was missing in your screenshot */}
          <p>
            Branch: <b>{branchDisplay}</b>
          </p>
          <p>
            Branch Code: <b>{branchCodeDisplay}</b>
          </p>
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
                {/* NEW — branch for this payment, from receipt prefix */}
                <span className="text-gray-500">
                  {" "}
                  — {nameFromReceiptCode(p.receiptNumber ?? p.ReceiptNumber)}
                </span>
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
