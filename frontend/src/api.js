// api.js - ONE place for all backend calls.
// If backend URL changes, change here only, not in every page.

import axios from "axios";

// Backend is on 8080 in Docker. Frontend is on 5173.
// Vite proxy would be better, but for assessment, direct URL is clearer.
const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL || "http://localhost:8080/api",
  headers: {
    "Content-Type": "application/json",
  },
});

// --- Branches ---
export const getBranches = () => api.get("/branches");
export const getPrograms = () => api.get("/programs");
export const getCourses = (programId) =>
  api.get(`/courses?programId=${programId}`);
// --- Students ---
export const getStudents = (branchId, search) =>
  api.get("/students", { params: { branchId, search } });
export const getStudentById = (id) => api.get(`/students/${id}`);

//Courses
export const createBranch = (data) => api.post("/branches", data);
export const createProgram = (data) => api.post("/programs", data);
export const createCourse = (data) => api.post("/courses", data);
export const deleteCourse = (id) => api.delete(`/courses/${id}`);
export const deleteProgram = (id) => api.delete(`/programs/${id}`);
export const updateCourseFee = (id, fee) =>
  api.patch(`/courses/${id}`, { fee });
// --- Enroll ---
export const enrollStudent = (data) => api.post("/students", data);

// --- Payments ---
// Idempotency-Key: same key = same payment, never double-charge.
// We generate a new UUID for every NEW payment click.
export const createPayment = (studentId, data, idempotencyKey) =>
  api.post(`/students/${studentId}/payments`, data, {
    headers: { "Idempotency-Key": idempotencyKey },
  });

// --- Reversal ---
export const reversePayment = (paymentId, reason) =>
  api.post(`/payments/${paymentId}/reversal`, { reason });

// --- Reports ---
export const getCollection = (branchId, date) =>
  api.get(`/branches/${branchId}/collections`, { params: { date } });
export const getDueReport = (branchId) =>
  api.get("/reports/due", { params: branchId ? { branchId } : {} });
export const getStudent = (id) => api.get(`/students/${id}`);
export const getStudentPayments = (id) => api.get(`/students/${id}/payments`);

export const getCollectionReport = (date, branchId) =>
  api.get("/reports/collection", { params: { date, branchId } });

export const getInvoice = (studentId) =>
  api.get(`/reports/invoice/${studentId}`);

export default api;
