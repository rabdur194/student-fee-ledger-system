// api.js - ONE place for all backend calls.
// If backend URL changes, change here only, not in every page.

import axios from "axios";

// Backend is on 8080 in Docker. Frontend is on 5173.
// Vite proxy would be better, but for assessment, direct URL is clearer.
const api = axios.create({
  baseURL: "http://localhost:8080/api",
  headers: {
    "Content-Type": "application/json",
  },
});

// --- Branches ---
export const getBranches = () => api.get("/branches");

// --- Students ---
export const getStudents = (branchId) =>
  api.get("/students", { params: { branchId } });

// --- Enroll ---
export const enrollStudent = (data) => api.post("/enrollments", data);

// --- Payments ---
// Idempotency-Key: same key = same payment, never double-charge.
// We generate a new UUID for every NEW payment click.
export const createPayment = (data, idempotencyKey) =>
  api.post("/payments", data, {
    headers: { "Idempotency-Key": idempotencyKey },
  });

// --- Reversal ---
export const reversePayment = (paymentId, reason) =>
  api.post(`/payments/${paymentId}/reverse`, { reason });

// --- Reports ---
export const getDueReport = (branchId, programId) =>
  api.get("/reports/due", { params: { branchId, programId } });

export const getCollectionReport = (date, branchId) =>
  api.get("/reports/collection", { params: { date, branchId } });

export const getInvoice = (studentId) =>
  api.get(`/reports/invoice/${studentId}`);

export default api;
