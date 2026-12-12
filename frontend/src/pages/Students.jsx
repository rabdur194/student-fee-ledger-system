import { useState, useEffect } from "react";
import { getStudents, getBranches } from "../api";

export default function Students() {
  const [students, setStudents] = useState([]);
  const [branches, setBranches] = useState([]);
  const [branchId, setBranchId] = useState("");
  const [search, setSearch] = useState("");

  const load = (bid, q) => {
    const b = bid !== undefined ? bid : branchId;
    const s = q !== undefined ? q : search;
    getStudents(b || undefined, s || undefined)
      .then((res) => setStudents(res.data))
      .catch(() => setStudents([]));
  };

  useEffect(() => {
    getBranches()
      .then((res) => setBranches(res.data))
      .catch(() => setBranches([]));
  }, []);

  // 1. LIVE: type → auto-search 300ms after you stop typing
  useEffect(() => {
    const timer = setTimeout(() => load(), 300);
    return () => clearTimeout(timer);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [branchId, search]);

  return (
    <div className="bg-white p-6 rounded shadow">
      <h1 className="text-2xl font-bold mb-4">Students</h1>

      <div className="flex gap-2 mb-4">
        <input
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          // 2. ENTER: search immediately, don't wait 300ms
          onKeyDown={(e) => {
            if (e.key === "Enter") load();
          }}
          placeholder="Search by name or mobile — type or press Enter"
          className="flex-1 border rounded px-3 py-2"
        />
        {/* 3. BUTTON: search immediately */}
        <button
          onClick={() => load()}
          className="bg-blue-600 hover:bg-blue-700 hover:shadow-md active:scale-95 transition-all duration-150 cursor-pointer text-white px-4 rounded"
        >
          Search
        </button>
        <select
          value={branchId}
          onChange={(e) => setBranchId(e.target.value)}
          className="border rounded px-3 py-2"
        >
          <option value="">All Branches</option>
          {branches.map((b) => (
            <option key={b.id} value={b.id}>
              {b.name}
            </option>
          ))}
        </select>
      </div>

      <table className="w-full text-sm">
        <thead>
          <tr className="border-b text-left">
            <th className="py-2">ID</th>
            <th>Name</th>
            <th>Mobile</th>
            <th>Program</th>
            <th>Courses</th>
            <th>Payable</th>
            <th>Paid</th>
            <th>Due</th>
          </tr>
        </thead>
        <tbody>
          {students.map((s) => (
            <tr
              key={s.id}
              className="border-b hover:bg-gray-50 transition-colors"
            >
              <td className="py-2">{s.id}</td>
              <td>{s.StudentName ?? s.studentName ?? s.name}</td>
              <td>{s.mobile}</td>
              <td>{s.programName ?? "-"}</td>
              <td>{(s.courses || []).join(", ") || "-"}</td>
              <td>{s.TotalPayable ?? s.totalPayable} Tk</td>
              <td>{s.Paid ?? s.paid} Tk</td>
              <td className="font-bold">{s.Due ?? s.due} Tk</td>
            </tr>
          ))}
        </tbody>
      </table>

      {students.length === 0 && (
        <p className="text-sm text-gray-500 mt-4">
          No students found. Enroll one first.
        </p>
      )}
    </div>
  );
}
