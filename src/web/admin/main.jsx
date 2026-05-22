import ReactDOM from "react-dom/client";
import { BrowserRouter } from "react-router-dom";
import "../src/index.css";
import AdminApp from "./AdminApp";

ReactDOM.createRoot(document.getElementById("root")).render(
  <BrowserRouter>
    <AdminApp />
  </BrowserRouter>,
);
