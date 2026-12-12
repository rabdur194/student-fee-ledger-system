import { useState, useEffect } from "react";
import { getBranches, getPrograms, getCourses, enrollStudent } from "../api";

export default function Enroll() {
  const [branches, setBranches] = useState([]);
  const [programs, setPrograms] = useState([]);
  const [courses, setCourses] = useState([]);
  const [selectedCourses, setSelectedCourses] = useState([]);

  const [form, setForm] = useState({
    name: "",
    mobile: "",
    branchId: "",
    programId: "",
    discountPercent: "",
  });
  const [message, setMessage] = useState("");
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    getBranches()
      .then((res) => setBranches(res.data))
      .catch(() => setBranches([]));
    getPrograms()
      .then((res) => setPrograms(res.data))
      .catch(() => setPrograms([]));
    getCourses()
      .then((res) => setCourses(res.data))
      .catch(() => setCourses([]));
  }, []);

  // When program changes, load its courses
  // No setState here when programId is empty - clearing is done in handleProgramChange below
  useEffect(() => {
    if (!form.programId) return;

    getCourses(form.programId)
      .then((res) => setCourses(res.data))
      .catch(() => setCourses([]));
  }, [form.programId]);

  const onChange = (e) => setForm({ ...form, [e.target.name]: e.target.value });

  // When user picks a new program, old courses are no longer valid - clear them here
  const handleProgramChange = (e) => {
    const programId = e.target.value;
    setForm({ ...form, programId });
    setCourses([]);
    setSelectedCourses([]);
  };

  const toggleCourse = (id) => {
    setSelectedCourses((prev) =>
      prev.includes(id) ? prev.filter((c) => c !== id) : [...prev, id],
    );
  };

  // LIVE CALCULATION - same formula as backend, for preview only
  const totalFee = courses
    .filter((c) => selectedCourses.includes(c.id))
    .reduce((sum, c) => sum + c.currentFee, 0);
  const discount = Math.round(
    totalFee * (Number(form.discountPercent || 0) / 100),
  );
  const payable = totalFee - discount;

  const onSubmit = async (e) => {
    e.preventDefault();
    setMessage("");
    setLoading(true);
    try {
      const payload = {
        studentName: form.name,
        mobile: form.mobile,
        branchId: Number(form.branchId),
        programId: Number(form.programId),
        discountPercent: Number(form.discountPercent || 0),
        courseIds: selectedCourses,
      };
      const res = await enrollStudent(payload);
      setMessage(
        `Enrolled! Student ID: ${res.data.studentId} | Payable: ${res.data.totalPayable} Tk`,
      );
      setForm({
        name: "",
        mobile: "",
        branchId: "",
        programId: "",
        discountPercent: "",
      });
      setCourses([]);
      setSelectedCourses([]);
    } catch (err) {
      setMessage(
        `❌ ${err.response?.data?.error || err.response?.data?.message || err.message}`,
      );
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
            pattern="[0-9]{11}"
            maxLength={11}
            title="Mobile must be 11 digits"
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

        {/* PROGRAM BOX - was missing */}
        <div>
          <label className="block text-sm font-medium">Program</label>
          <select
            name="programId"
            value={form.programId}
            onChange={handleProgramChange}
            required
            className="w-full border rounded px-3 py-2"
          >
            <option value="">Select Program</option>
            {programs.map((p) => (
              <option key={p.id} value={p.id}>
                {p.name}
              </option>
            ))}
          </select>
        </div>
        {/* COURSE BOX */}
        <div>
          <label className="block text-sm font-medium">Courses</label>

          {!form.programId && (
            <p className="text-sm text-gray-500">Select a program first</p>
          )}

          {form.programId &&
            courses.filter((c) => c.programId === Number(form.programId))
              .length === 0 && (
              <p className="text-sm text-amber-800">
                No courses in this program yet — Admin can add courses in Admin
                / Setup Panel
              </p>
            )}

          <div className="space-y-1 mt-1">
            {courses
              .filter((c) => c.programId === Number(form.programId))
              .map((c) => (
                <label
                  key={c.id}
                  className="flex justify-between border rounded px-3 py-2 cursor-pointer"
                >
                  <span>
                    <input
                      type="checkbox"
                      checked={selectedCourses.includes(c.id)}
                      onChange={() => toggleCourse(c.id)}
                      className="mr-2"
                    />
                    {c.name}
                  </span>
                  <span>{c.currentFee} Tk</span>
                </label>
              ))}
          </div>
        </div>

        <div>
          <label className="block text-sm font-medium">Discount (%)</label>
          <input
            name="discountPercent"
            type="number"
            min="0"
            max="100"
            value={form.discountPercent}
            onChange={onChange}
            className="w-full border rounded px-3 py-2"
            placeholder="0 = no discount, 10 = 10% off"
          />
        </div>

        {/* PAYABLE BOX - live preview, was missing */}
        <div className="bg-gray-50 border rounded p-3 text-sm space-y-1">
          <div className="flex justify-between">
            <span>Total Fee:</span>
            <span>{totalFee} Tk</span>
          </div>
          <div className="flex justify-between">
            <span>Discount:</span>
            <span>- {discount} Tk</span>
          </div>
          <div className="flex justify-between font-bold text-base">
            <span>Payable:</span>
            <span>{payable} Tk</span>
          </div>
        </div>

        <button
          type="submit"
          disabled={loading || selectedCourses.length === 0}
          className="w-full bg-blue-600 text-white py-2 rounded hover:bg-blue-700 disabled:bg-gray-400"
        >
          {loading ? "Enrolling..." : "Enroll Student"}
        </button>
      </form>
      {message && <p className="mt-4 text-sm">{message}</p>}
    </div>
  );
}
