// Payment.jsx - Cashier takes payment.
// THE critical rule: Double-click must NEVER double-charge.
// Solution: Idempotency-Key + Disable button while loading.

import { useState, useEffect } from "react";
import { getStudents, createPayment } from "../api";

export default function Payment() {
  const [students, setStudents] = useState([]);
  const [studentId, setStudentId] = useState("");
  const [amount, setAmount] = useState("");
  const [message, setMessage] = useState("");
  const [receipt, setReceipt] = useState(null);
  const [loading, setLoading] = useState(false);

  const branchId = localStorage.getItem("branchId") || "";

  // Load students for selected branch
  useEffect(() => {
    getStudents(branchId || undefined)
      .then((res) => setStudents(res.data))
      .catch(() => setStudents([]));
  }, [branchId]);

  const onPay = async (e) => {
    e.preventDefault();
    setMessage("");
    setReceipt(null);
    setLoading(true);

    try {
      // 1. Generate a NEW Idempotency-Key for THIS payment only.
      // crypto.randomUUID() = "a1b2c3d4-..." - unique every time.
      // If user clicks twice, browser sends SAME key twice (because loading=true blocks 2nd click),
      // but even if network retries, backend sees same key and returns SAME receipt, not a 2nd payment.
      const idempotencyKey = crypto.randomUUID();

      const payload = {
        studentId: Number(studentId),
        branchId: Number(branchId) || 1,
        amount: Number(amount),
        // Backend uses Dhaka date. We send today.
        receivedAt: new Date().toISOString(),
      };

      const res = await createPayment(payload, idempotencyKey);

      // Success: show receipt number
      setReceipt(res.data);
      setMessage(`✅ Payment Success! Receipt: ${res.data.receiptNumber}`);
      setAmount("");
    } catch (err) {
      // If backend says "Duplicate" or "Overpay" or "Future date", show it
      setMessage(`❌ ${err.response?.data?.message || err.message}`);
    } finally {
      setLoading(false);
    }
  };

  // Find selected student to show due
  const selected = students.find((s) => String(s.id) === String(studentId));

  return (
    <div className="max-w-lg bg-white p-6 rounded shadow">
      <h1 className="text-2xl font-bold mb-4">Take Payment</h1>

      <form onSubmit={onPay} className="space-y-4">
        <div>
          <label className="block text-sm font-medium">Student</label>
          <select
            value={studentId}
            onChange={(e) => setStudentId(e.target.value)}
            required
            className="w-full border rounded px-3 py-2"
          >
            <option value="">Select Student</option>
            {students.map((s) => (
              <option key={s.id} value={s.id}>
                {s.name} - {s.mobile} (Due:{" "}
                {s.totalPayable - (s.totalPaid || 0)} Tk)
              </option>
            ))}
          </select>
        </div>

        {selected && (
          <div className="bg-gray-50 p-3 rounded text-sm">
            <p>
              Total Payable: <b>{selected.totalPayable} Tk</b>
            </p>
            <p>
              Total Paid: <b>{selected.totalPaid || 0} Tk</b>
            </p>
            <p>
              Due: <b>{selected.totalPayable - (selected.totalPaid || 0)} Tk</b>
            </p>
          </div>
        )}

        <div>
          <label className="block text-sm font-medium">Amount (Tk)</label>
          <input
            type="number"
            value={amount}
            onChange={(e) => setAmount(e.target.value)}
            required
            className="w-full border rounded px-3 py-2"
            placeholder="5000"
          />
        </div>

        {/* Disable while loading = user CANNOT double-click */}
        <button
          type="submit"
          disabled={loading}
          className="w-full bg-green-600 text-white py-2 rounded hover:bg-green-700 disabled:bg-gray-400"
        >
          {loading ? "Processing... Please wait" : "Take Payment"}
        </button>
      </form>

      {message && <p className="mt-4 text-sm">{message}</p>}

      {receipt && (
        <div className="mt-4 border p-4 rounded bg-green-50">
          <h3 className="font-bold">Receipt</h3>
          <p>Receipt No: {receipt.receiptNumber}</p>
          <p>Amount: {receipt.amount} Tk</p>
          <p>Student ID: {receipt.studentId}</p>
        </div>
      )}
    </div>
  );
}
