import { useState, useEffect } from "react";
import {
  getStudents,
  getStudentById,
  createPayment,
  reversePayment,
  getBranches,
} from "../api";

export default function Payment() {
  const [query, setQuery] = useState("");
  const [allStudents, setAllStudents] = useState([]);
  const [matches, setMatches] = useState([]);
  const [selectedId, setSelectedId] = useState("");
  const [student, setStudent] = useState(null);
  const [amount, setAmount] = useState("");
  const [date, setDate] = useState(new Date().toISOString().slice(0, 10));
  const [msg, setMsg] = useState("");
  const [branches, setBranches] = useState([]);

  // LOAD ALL ON OPEN — dropdown shows all students
  useEffect(() => {
    getStudents(undefined, undefined)
      .then((res) => {
        const list = res.data || [];
        setAllStudents(list);
        setMatches(list);
      })
      .catch(() => {
        setAllStudents([]);
        setMatches([]);
      });
    // Load branches for name + code lookup
    getBranches()
      .then((r) => setBranches(r.data || []))
      .catch(() => setBranches([]));
  }, []);

  const filterList = (q) => {
    const text = q.trim().toLowerCase();
    if (!text) return allStudents;
    return allStudents.filter((s) => {
      const name = (
        s.studentName ??
        s.StudentName ??
        s.name ??
        ""
      ).toLowerCase();
      const mobile = (s.mobile ?? "").toLowerCase();
      return (
        name.includes(text) || mobile.includes(text) || String(s.id) === text
      );
    });
  };

  const loadStudent = async (id) => {
    const s = await getStudentById(id).catch(() => null);
    if (s?.data) {
      setStudent(s.data);
      setSelectedId(String(s.data.id));
    }
  };

  // PATH 1 — SEARCH ALONE: type + Search / Enter -> shows full details, no dropdown needed
  // If 1 match -> that student. If 2+ matches (abdur = 2) -> first match's details + dropdown stays filtered so you can switch
  const searchNow = async () => {
    const filtered = filterList(query);
    setMatches(filtered);
    if (filtered.length === 0) {
      setStudent(null);
      setSelectedId("");
      setMsg("No student found");
      return;
    }
    setMsg("");
    await loadStudent(filtered[0].id);
  };

  // PATH 2 — DROPDOWN ALONE: pick -> shows full details, no search needed
  const handleSelect = async (e) => {
    const id = e.target.value;
    setSelectedId(id);
    if (id) await loadStudent(id);
    else setStudent(null);
  };

  // LIVE TYPE — only filters dropdown, does NOT steal your selection
  // Type abdu -> dropdown shrinks to 2 Abdurs, details stay until you press Search or pick
  useEffect(() => {
    const timer = setTimeout(() => {
      setMatches(filterList(query));
    }, 300);
    return () => clearTimeout(timer);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [query, allStudents]);

  const pay = async () => {
    if (!student) return setMsg("Select a student first");
    if (!amount || Number(amount) <= 0) return setMsg("Amount must be > 0");
    const key = crypto.randomUUID();
    try {
      const res = await createPayment(
        student.id,
        { amount: Number(amount), receivedAt: date },
        key,
      );
      setMsg(
        `Paid! Receipt ${res.data.receiptNumber ?? res.data.ReceiptNumber}`,
      );
      setAmount("");
      await loadStudent(student.id);
    } catch (err) {
      setMsg(
        err.response?.data?.error ||
          err.response?.data?.Error ||
          "Payment failed",
      );
    }
  };

  const due = student ? (student.due ?? student.Due ?? 0) : 0;
  const paid = student ? (student.paid ?? student.Paid ?? 0) : 0;
  const payments = student ? student.payments || student.Payments || [] : [];

  // --- Branch helpers ---
  const branchOfStudent = (s) => {
    if (!s) return { name: "-", code: "-" };
    const name = s.branchName ?? s.BranchName;
    const code = s.branchCode ?? s.BranchCode;
    if (name) return { name, code: code || "-" };
    const id = s.branchId ?? s.BranchId;
    const b = branches.find((x) => String(x.id) === String(id));
    if (b) return { name: b.name, code: b.code };
    return { name: id ? `Branch ${id}` : "-", code: "-" };
  };

  const codeFromReceipt = (receipt) => {
    if (!receipt) return "-";
    return String(receipt).split("-")[0] || "-";
  };
  const nameFromReceiptCode = (receipt) => {
    const code = codeFromReceipt(receipt);
    const b = branches.find((x) => String(x.code) === String(code));
    return b ? `${b.name} (${b.code})` : `Code ${code}`;
  };

  const studentBranch = branchOfStudent(student);

  return (
    <div className="bg-white p-6 rounded shadow max-w-2xl space-y-4">
      <h1 className="text-2xl font-bold">Take Payment</h1>

      <div className="flex gap-2">
        <input
          value={query}
          onChange={(e) => setQuery(e.target.value)}
          onKeyDown={(e) => {
            if (e.key === "Enter") searchNow();
          }}
          placeholder="Search by name, mobile, or ID — e.g. abdu"
          className="border rounded px-3 py-2 flex-1"
        />
        <button
          onClick={searchNow}
          className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded cursor-pointer"
        >
          Search
        </button>
      </div>

      <select
        value={selectedId}
        onChange={handleSelect}
        className="border rounded px-3 py-2 w-full"
      >
        <option value="">Select Student — {matches.length} found</option>
        {matches.map((m) => {
          const b = branchOfStudent(m);
          return (
            <option key={m.id} value={m.id}>
              {m.studentName ?? m.StudentName ?? m.name} — ID {m.id} —{" "}
              {m.mobile} — {b.name} ({b.code}) — Due {m.due ?? m.Due} Tk
            </option>
          );
        })}
      </select>

      {student && (
        <div className="space-y-3">
          <p className="text-sm">
            <b>{student.studentName ?? student.StudentName ?? student.name}</b>{" "}
            — Due <b>{due} Tk</b> — Paid {paid} Tk
          </p>
          {/* NEW — Branch was missing here */}
          <p className="text-sm">
            Branch:{" "}
            <b>
              {studentBranch.name} ({studentBranch.code})
            </b>{" "}
            — Branch Code: <b>{studentBranch.code}</b>
          </p>
          <div className="flex gap-2">
            <input
              type="number"
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
              placeholder="Amount"
              className="border rounded px-3 py-2 flex-1"
            />
            <input
              type="date"
              value={date}
              onChange={(e) => setDate(e.target.value)}
              className="border rounded px-3 py-2"
            />
            <button
              onClick={pay}
              className="bg-green-600 hover:bg-green-700 text-white px-4 py-2 rounded cursor-pointer"
            >
              Take Payment
            </button>
          </div>

          <h3 className="font-bold">Payments</h3>
          {payments.map((p) => (
            <div
              key={p.id}
              className="flex justify-between text-sm py-1 border-b"
            >
              <span>
                {p.receiptNumber ?? p.ReceiptNumber} —{" "}
                {nameFromReceiptCode(p.receiptNumber ?? p.ReceiptNumber)} —{" "}
                {p.amount ?? p.Amount} Tk{" "}
                {(p.isReversed ?? p.IsReversed) ? "(REVERSED)" : ""}
              </span>
              {!(p.isReversed ?? p.IsReversed) && (
                <button
                  onClick={async () => {
                    const reason = prompt("Reversal reason?");
                    if (!reason) return;
                    await reversePayment(p.id, reason).catch((e) =>
                      setMsg(e.response?.data?.error || "Reversal failed"),
                    );
                    await loadStudent(student.id);
                  }}
                  className="text-red-600 cursor-pointer"
                >
                  Reverse
                </button>
              )}
            </div>
          ))}
        </div>
      )}

      {msg && <p className="text-sm font-medium">{msg}</p>}
    </div>
  );
}
