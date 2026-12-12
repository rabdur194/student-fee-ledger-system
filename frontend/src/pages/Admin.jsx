import { useState, useEffect } from "react";
import {
  createBranch,
  getBranches,
  createProgram,
  createCourse,
  getCourses,
  getPrograms,
  updateCourseFee,
  deleteCourse,
  deleteProgram,
} from "../api";

export default function Admin() {
  const [branchName, setBranchName] = useState("");
  const [branchCode, setBranchCode] = useState("");
  const [branches, setBranches] = useState([]);
  const [programName, setProgramName] = useState("");
  const [programs, setPrograms] = useState([]);
  const [courses, setCourses] = useState([]);

  // New Course form
  const [courseProgramId, setCourseProgramId] = useState("");
  const [courseName, setCourseName] = useState("");
  const [courseFee, setCourseFee] = useState("");

  const [newFee, setNewFee] = useState({});
  const [message, setMessage] = useState("");

  useEffect(() => {
    getBranches()
      .then((r) => setBranches(r.data))
      .catch(() => setBranches([]));
    getCourses()
      .then((r) => setCourses(r.data))
      .catch(() => setCourses([]));
    getPrograms()
      .then((r) => setPrograms(r.data))
      .catch(() => setPrograms([]));
  }, []);

  const onBranch = async (e) => {
    e.preventDefault();
    try {
      const r = await createBranch({ name: branchName, code: branchCode });
      setMessage(`Branch created: ${r.data.name} (${r.data.code})`);
      setBranchName("");
      setBranchCode("");
      // Refresh list so new branch appears instantly
      const list = await getBranches();
      setBranches(list.data);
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
      const list = await getPrograms();
      setPrograms(list.data);
    } catch (err) {
      setMessage(`❌ ${err.response?.data?.error || err.message}`);
    }
  };

  const onCourse = async (e) => {
    e.preventDefault();
    try {
      const r = await createCourse({
        programId: Number(courseProgramId),
        name: courseName,
        fee: Number(courseFee),
      });
      setMessage(
        `Course created: ${r.data.name} — ${r.data.currentFee} Tk in ${programs.find((p) => p.id === Number(courseProgramId))?.name}`,
      );
      setCourseName("");
      setCourseFee("");
      setCourseProgramId("");
      const list = await getCourses();
      setCourses(list.data);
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

      {/* 1. New Branch */}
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
        <button className="bg-blue-600 hover:bg-blue-700 hover:shadow-md active:scale-95 transition-all duration-150 cursor-pointer text-white px-4 py-2 rounded">
          Create Branch
        </button>
      </form>

      {/* 1b. Branches list — THIS WAS MISSING */}
      <div className="bg-white p-4 rounded shadow">
        <h2 className="font-bold mb-2">Branches</h2>
        <p className="text-sm text-gray-500 mb-3">
          Code is 3 digits. It is the first part of every receipt. Example:
          Branch 001 → Receipt 001-0000010
        </p>
        {branches.length === 0 ? (
          <p className="text-sm text-gray-500">
            No branches yet. Create one above.
          </p>
        ) : (
          <ul className="space-y-1">
            {branches.map((b) => (
              <li key={b.id} className="flex justify-between text-sm">
                <span>• {b.name}</span>
                <span className="font-semibold">
                  Code: {b.code} | ID: {b.id}
                </span>
              </li>
            ))}
          </ul>
        )}
      </div>

      {/* 2. New Program */}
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
        <button className="bg-emerald-600 hover:bg-emerald-700 hover:shadow-md active:scale-95 transition-all duration-150 cursor-pointer text-white px-4 py-2 rounded">
          Create Program
        </button>
      </form>

      {/* 3. Programs list */}
      <div className="bg-white p-4 rounded shadow">
        <h2 className="font-bold mb-2">Programs</h2>
        {programs.length === 0 ? (
          <p className="text-sm text-gray-500">No programs yet.</p>
        ) : (
          <ul className="space-y-1">
            {programs.map((p) => (
              <li key={p.id} className="flex justify-between text-sm">
                <span>• {p.name}</span>
                <button
                  onClick={async () => {
                    if (!confirm(`Delete program ${p.name}?`)) return;
                    try {
                      await deleteProgram(p.id);
                      setPrograms(programs.filter((x) => x.id !== p.id));
                      setMessage(`Program deleted: ${p.name}`);
                    } catch (err) {
                      setMessage(
                        `❌ ${err.response?.data?.error || err.message}`,
                      );
                    }
                  }}
                  className="text-red-600 hover:text-red-800 hover:underline cursor-pointer transition-colors text-xs"
                >
                  Delete
                </button>
              </li>
            ))}
          </ul>
        )}
      </div>

      {/* 4. NEW COURSE  */}
      <form
        onSubmit={onCourse}
        className="bg-white p-4 rounded shadow space-y-2"
      >
        <h2 className="font-bold">
          New Course (fee lives here, not on Program)
        </h2>
        <select
          value={courseProgramId}
          onChange={(e) => setCourseProgramId(e.target.value)}
          className="w-full border rounded px-3 py-2"
          required
        >
          <option value="">Select Program...</option>
          {programs.map((p) => (
            <option key={p.id} value={p.id}>
              {p.name}
            </option>
          ))}
        </select>
        <input
          value={courseName}
          onChange={(e) => setCourseName(e.target.value)}
          placeholder="Course name, e.g. React"
          className="w-full border rounded px-3 py-2"
          required
        />
        <input
          type="number"
          min="1"
          value={courseFee}
          onChange={(e) => setCourseFee(e.target.value)}
          placeholder="Fee, e.g. 5000"
          className="w-full border rounded px-3 py-2"
          required
        />
        <button className="bg-purple-600 hover:bg-purple-700 hover:shadow-md active:scale-95 transition-all duration-150 cursor-pointer text-white px-4 py-2 rounded">
          Create Course
        </button>
      </form>

      {/* 5. Courses - Update Fee */}
      <div className="bg-white p-4 rounded shadow">
        <h2 className="font-bold mb-2">Courses — Update Fee</h2>
        <p className="text-sm text-gray-500 mb-3">
          Changing fee does NOT change already-enrolled students.<br></br>
          NB: Can not Delete courses - Where students have already enrolled.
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
                className="bg-amber-500 hover:bg-amber-600 hover:shadow-md active:scale-95 transition-all duration-150 cursor-pointer text-white px-3 py-1 rounded text-sm"
              >
                Update
              </button>
              <button
                onClick={async () => {
                  if (!confirm(`Delete course ${c.name}?`)) return;
                  try {
                    await deleteCourse(c.id);
                    setCourses(courses.filter((x) => x.id !== c.id));
                    setMessage(`Course deleted: ${c.name}`);
                  } catch (err) {
                    setMessage(
                      `❌ ${err.response?.data?.error || err.message}`,
                    );
                  }
                }}
                className="bg-red-500 hover:bg-red-600 hover:shadow-md active:scale-95 transition-all duration-150 cursor-pointer text-white px-3 py-1 rounded text-sm"
              >
                Delete
              </button>
            </div>
          ))}
        </div>
      </div>

      {message && <p className="text-sm">{message}</p>}
    </div>
  );
}
