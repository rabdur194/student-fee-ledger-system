// App.jsx - Routes: URL -> Page
import { BrowserRouter, Routes, Route } from "react-router-dom";
import Layout from "./components/Layout";
import Dashboard from "./pages/Dashboard";
import Enroll from "./pages/Enroll";
import Payment from "./pages/Payment";
import Reports from "./pages/Reports";
import Invoice from "./pages/Invoice";
import Students from "./pages/Students";
import Admin from "./pages/Admin";

export default function App() {
  return (
    <BrowserRouter>
      <Layout>
        <Routes>
          <Route path="/" element={<Dashboard />} />
          <Route path="/students" element={<Students />} />
          <Route path="/enroll" element={<Enroll />} />
          <Route path="/payment" element={<Payment />} />
          <Route path="/reports" element={<Reports />} />
          <Route path="/invoice" element={<Invoice />} />
          <Route path="/admin" element={<Admin />} />
          <Route path="/reports" element={<Reports />} />
          <Route path="/invoice" element={<Invoice />} />
        </Routes>
      </Layout>
    </BrowserRouter>
  );
}
