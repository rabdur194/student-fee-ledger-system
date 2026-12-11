import { useState, useEffect } from "react";
import {
  getStudents,
  getStudentById,
  createPayment,
  reversePayment,
} from "../api";

export default function Payment() {
  const [students, setStudents] = useState([]);
  const [search, setSearch] = useState("");
  const [selectedId, setSelectedId] = useState("");
  const [detail, setDetail] = useState(null);
  const [amount, setAmount] = useState("");
  const [date, setDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [message, setMessage] = useState("");
  const [reverseReason, setReverseReason] = useState("");
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    getStudents(undefined, undefined)
      .then((res) => setStudents(res.data))
      .catch(() => setStudents([]));
  }, []);

  const onSelectStudent = async (id) => {
    setSelectedId(id);
    setMessage("");
    if (!id) {
      setDetail(null);
      return;
    }
    const res = await getStudentById(id);
    setDetail(res.data);
  };

  const onSearch = () => {
    getStudents(undefined, search || undefined)
      .then((res) => setStudents(res.data))
      .catch(() => setStudents([]));
  };

  const onPay = async (e) => {
    e.preventDefault();
    setMessage("");
    setLoading(true);
    try {
      // New UUID for every NEW payment click - double-click = same key? No, new key each click.
      // To prevent double-click duplicate, we generate key once per submit and disable button while loading.
      const key = crypto.randomUUID();
      const res = await createPayment(
        selectedId,
        { amount: Number(amount), receivedAt: date },
        key,
      );
      setMessage(
        `Paid! Receipt: ${res.data.receiptNumber} | Amount: ${res.data.amount} Tk`,
      );
      setAmount("");
      // Refresh detail to show new Due
      const d = await getStudentById(selectedId);
      setDetail(d.data);
    } catch (err) {
      setMessage(`❌ ${err.response?.data?.error || err.message}`);
    } finally {
      setLoading(false);
    }
  };

  const onReverse = async (paymentId) => {
    if (!reverseReason.trim()) {
      setMessage("❌ Reason is required for reversal");
      return;
    }
    try {
      await reversePayment(paymentId, reverseReason);
      setMessage(`Reversed payment ${paymentId}`);
      setReverseReason("");
      const d = await getStudentById(selectedId);
      setDetail(d.data);
    } catch (err) {
      setMessage(`❌ ${err.response?.data?.error || err.message}`);
    }
  };

  return (
    <div className="bg-white p-6 rounded shadow max-w-2xl">
      <h1 className="text-2xl font-bold mb-4">Take Payment</h1>

      <div className="flex gap-2 mb-4">
        <input
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          placeholder="Search student by name/mobile"
          className="flex-1 border rounded px-3 py-2"
        />
        <button
          onClick={onSearch}
          className="bg-gray-600 text-white px-4 rounded"
        >
          Search
        </button>
      </div>

      <select
        value={selectedId}
        onChange={(e) => onSelectStudent(e.target.value)}
        className="w-full border rounded px-3 py-2 mb-4"
      >
        <option value="">Select Student</option>
        {students.map((s) => (
          <option key={s.id} value={s.id}>
            {s.studentName} — {s.mobile} — Due: {s.due} Tk
          </option>
        ))}
      </select>

      {detail && (
        <div className="bg-gray-50 border rounded p-3 text-sm space-y-1 mb-4">
          <div className="flex justify-between">
            <span>Student:</span>
            <span className="font-bold">{detail.studentName}</span>
          </div>
          <div className="flex justify-between">
            <span>Payable:</span>
            <span>{detail.totalPayable} Tk</span>
          </div>
          <div className="flex justify-between">
            <span>Paid:</span>
            <span>{detail.paid} Tk</span>
          </div>
          <div className="flex justify-between font-bold">
            <span>Due:</span>
            <span>{detail.due} Tk</span>
          </div>
        </div>
      )}

      {detail && detail.due > 0 && (
        <form onSubmit={onPay} className="space-y-3 mb-6">
          <div>
            <label className="block text-sm font-medium">Amount (Tk)</label>
            <input
              type="number"
              min="1"
              max={detail.due}
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
              required
              className="w-full border rounded px-3 py-2"
              placeholder={`Max ${detail.due}`}
            />
          </div>
          <div>
            <label className="block text-sm font-medium">Received Date</label>
            <input
              type="date"
              value={date}
              onChange={(e) => setDate(e.target.value)}
              required
              className="w-full border rounded px-3 py-2"
            />
          </div>
          <button
            disabled={loading}
            className="w-full bg-blue-600 text-white py-2 rounded disabled:bg-gray-400"
          >
            {loading ? "Processing..." : "Take Payment"}
          </button>
        </form>
      )}

      {detail && detail.payments?.length > 0 && (
        <div>
          <h2 className="font-bold mb-2">Payments</h2>
          <div className="space-y-2">
            {detail.payments.map((p) => (
              <div
                key={p.id}
                className="border rounded px-3 py-2 flex justify-between items-center text-sm"
              >
                <span>
                  {p.receiptNumber} — {p.amount} Tk —{" "}
                  {p.isReversed ? "REVERSED" : "Valid"}
                </span>
                {!p.isReversed && (
                  <button
                    onClick={() => onReverse(p.id)}
                    className="bg-red-600 text-white px-3 py-1 rounded text-xs"
                  >
                    Reverse
                  </button>
                )}
              </div>
            ))}
          </div>
          <div className="mt-3">
            <input
              value={reverseReason}
              onChange={(e) => setReverseReason(e.target.value)}
              placeholder="Reversal reason (required)"
              className="w-full border rounded px-3 py-2"
            />
          </div>
        </div>
      )}

      {message && <p className="mt-4 text-sm">{message}</p>}
    </div>
  );
}
