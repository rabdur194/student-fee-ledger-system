import { useState, useEffect } from "react";
import {
  createBranch,
  createProgram,
  getCourses,
  updateCourseFee,
} from "../api";

export default function Admin() {
  const [branchName, setBranchName] = useState("");
  const [branchCode, setBranchCode] = useState("");
  const [programName, setProgramName] = useState("");
  const [courses, setCourses] = useState([]);
  const [newFee, setNewFee] = useState({});
  const [message, setMessage] = useState("");

  useEffect(() => {
    getCourses()
      .then((r) => setCourses(r.data))
      .catch(() => setCourses([]));
  }, []);

  const onBranch = async (e) => {
    e.preventDefault();
    try {
      const r = await createBranch({ name: branchName, code: branchCode });
      setMessage(`Branch created: ${r.data.name} (${r.data.code})`);
      setBranchName("");
      setBranchCode("");
    } catch (err) {
      setMessage(`❌ ${err.response?.data?.error || err.message}`);
    }
  };

  const onProgram = async (e) => {
    e.preventDefault();
    try {
      const r = await createProgram({ name: programName });
      setMessage(`Program created: ${r.data.name}`);
      setProgramName("");
    } catch (err) {
      setMessage(`❌ ${err.response?.data?.error || err.message}`);
    }
  };

  const onFee = async (id) => {
    try {
      const r = await updateCourseFee(id, Number(newFee[id]));
      setMessage(
        `Fee updated: ${r.data.name} → ${r.data.currentFee} Tk (old students NOT affected - SnapshotFee)`,
      );
      setCourses(courses.map((c) => (c.id === id ? r.data : c)));
    } catch (err) {
      setMessage(`❌ ${err.response?.data?.error || err.message}`);
    }
  };

  return (
    <div className="space-y-6 max-w-2xl">
      <h1 className="text-2xl font-bold">Admin / Setup</h1>

      <form
        onSubmit={onBranch}
        className="bg-white p-4 rounded shadow space-y-2"
      >
        <h2 className="font-bold">New Branch</h2>
        <input
          value={branchName}
          onChange={(e) => setBranchName(e.target.value)}
          placeholder="Branch name, e.g. Mirpur"
          className="w-full border rounded px-3 py-2"
          required
        />
        <input
          value={branchCode}
          onChange={(e) => setBranchCode(e.target.value)}
          placeholder="Code, e.g. 001"
          className="w-full border rounded px-3 py-2"
          required
        />
        <button className="bg-blue-600 text-white px-4 py-2 rounded">
          Create Branch
        </button>
      </form>

      <form
        onSubmit={onProgram}
        className="bg-white p-4 rounded shadow space-y-2"
      >
        <h2 className="font-bold">New Program</h2>
        <input
          value={programName}
          onChange={(e) => setProgramName(e.target.value)}
          placeholder="Program, e.g. HSC"
          className="w-full border rounded px-3 py-2"
          required
        />
        <button className="bg-emerald-600 text-white px-4 py-2 rounded">
          Create Program
        </button>
      </form>

      <div className="bg-white p-4 rounded shadow">
        <h2 className="font-bold mb-2">Courses — Update Fee</h2>
        <p className="text-sm text-gray-500 mb-3">
          Changing fee does NOT change already-enrolled students.
        </p>
        <div className="space-y-2">
          {courses.map((c) => (
            <div key={c.id} className="flex gap-2 items-center">
              <span className="flex-1 text-sm">
                {c.name} — {c.currentFee} Tk
              </span>
              <input
                type="number"
                min="1"
                value={newFee[c.id] || ""}
                onChange={(e) =>
                  setNewFee({ ...newFee, [c.id]: e.target.value })
                }
                placeholder="New fee"
                className="w-28 border rounded px-2 py-1"
              />
              <button
                onClick={() => onFee(c.id)}
                className="bg-amber-500 text-white px-3 py-1 rounded text-sm"
              >
                Update
              </button>
            </div>
          ))}
        </div>
      </div>

      {message && <p className="text-sm">{message}</p>}
    </div>
  );
}
