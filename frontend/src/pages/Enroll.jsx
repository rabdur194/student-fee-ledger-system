// Enroll.jsx - Cashier enrolls a new student.
// Flow: Fill form -> POST /enrollments -> Show success + Student ID

import { useState, useEffect } from "react";
import { getBranches, enrollStudent } from "../api";

export default function Enroll() {
  const [branches, setBranches] = useState([]);
  const [form, setForm] = useState({
    name: "",
    mobile: "",
    branchId: "",
    programId: "",
    totalFee: "",
    discount: "",
  });
  const [message, setMessage] = useState("");
  const [loading, setLoading] = useState(false);

  // Load branches for dropdown
  useEffect(() => {
    getBranches()
      .then((res) => setBranches(res.data))
      .catch(() => setBranches([]));
  }, []);

  const onChange = (e) => {
    setForm({ ...form, [e.target.name]: e.target.value });
  };

  const onSubmit = async (e) => {
    e.preventDefault();
    setMessage("");
    setLoading(true);

    try {
      // Convert strings to numbers - backend expects numbers
      const payload = {
        name: form.name,
        mobile: form.mobile,
        branchId: Number(form.branchId),
        // For now, programId is optional. If empty, send 1 (default program).
        // In real app, I'd load programs from API.
        programId: form.programId ? Number(form.programId) : 1,
        totalFee: Number(form.totalFee),
        discount: Number(form.discount || 0),
      };

      const res = await enrollStudent(payload);
      setMessage(
        `✅ Enrolled! Student ID: ${res.data.id || res.data.studentId || "OK"}`,
      );
      // Clear form for next student
      setForm({
        name: "",
        mobile: "",
        branchId: "",
        programId: "",
        totalFee: "",
        discount: "",
      });
    } catch (err) {
      // Backend returns { message: "..." } on error
      setMessage(`❌ ${err.response?.data?.message || err.message}`);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="max-w-lg bg-white p-6 rounded shadow">
      <h1 className="text-2xl font-bold mb-4">Enroll Student</h1>

      <form onSubmit={onSubmit} className="space-y-4">
        <div>
          <label className="block text-sm font-medium">Student Name</label>
          <input
            name="name"
            value={form.name}
            onChange={onChange}
            required
            className="w-full border rounded px-3 py-2"
            placeholder="e.g. Rahim Uddin"
          />
        </div>

        <div>
          <label className="block text-sm font-medium">
            Mobile (11 digits)
          </label>
          <input
            name="mobile"
            value={form.mobile}
            onChange={onChange}
            required
            className="w-full border rounded px-3 py-2"
            placeholder="01712345678"
          />
        </div>

        <div>
          <label className="block text-sm font-medium">Branch</label>
          <select
            name="branchId"
            value={form.branchId}
            onChange={onChange}
            required
            className="w-full border rounded px-3 py-2"
          >
            <option value="">Select Branch</option>
            {branches.map((b) => (
              <option key={b.id} value={b.id}>
                {b.name}
              </option>
            ))}
          </select>
        </div>

        <div className="grid grid-cols-2 gap-4">
          <div>
            <label className="block text-sm font-medium">Total Fee (Tk)</label>
            <input
              name="totalFee"
              type="number"
              value={form.totalFee}
              onChange={onChange}
              required
              className="w-full border rounded px-3 py-2"
              placeholder="10000"
            />
          </div>
          <div>
            <label className="block text-sm font-medium">Discount (Tk)</label>
            <input
              name="discount"
              type="number"
              value={form.discount}
              onChange={onChange}
              className="w-full border rounded px-3 py-2"
              placeholder="0"
            />
          </div>
        </div>

        <button
          type="submit"
          disabled={loading}
          className="w-full bg-blue-600 text-white py-2 rounded hover:bg-blue-700 disabled:bg-gray-400"
        >
          {loading ? "Enrolling..." : "Enroll Student"}
        </button>
      </form>

      {message && <p className="mt-4 text-sm">{message}</p>}
    </div>
  );
}
