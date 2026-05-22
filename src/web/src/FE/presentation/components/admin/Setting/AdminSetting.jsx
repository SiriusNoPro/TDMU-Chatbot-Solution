/* eslint-disable react-hooks/set-state-in-effect */
import React, { useEffect, useState } from "react";
import { settingsGatewayApi } from "../../../../../services/adminGateway";
import { notifyError, notifyInfo, notifySuccess } from "../../../../../utils/feedback";
import "../AdminWorkspace.css";

const DEFAULT_SETTINGS = {
  systemName: "TDMU AI Platform",
  supportEmail: "support@tdmu.edu.vn",
  maintenanceMode: false,
  enableMiniChat: true,
  defaultAudience: "public",
  integrations: [
    { id: "content-service", name: "Content Service", enabled: true },
    { id: "map-service", name: "Map Service", enabled: true },
    { id: "schedule-service", name: "Schedule Service", enabled: true },
    { id: "support-service", name: "Support Service", enabled: true },
  ],
};

function AdminSetting() {
  const [settings, setSettings] = useState(DEFAULT_SETTINGS);
  const [status, setStatus] = useState("");

  const loadSettings = async () => {
    try {
      const result = await settingsGatewayApi.getSettings();
      setSettings({ ...DEFAULT_SETTINGS, ...(result || {}) });
      setStatus("");
      notifyInfo("Đã tải cấu hình hệ thống.", "Cài đặt admin");
    } catch (error) {
      setSettings(DEFAULT_SETTINGS);
      setStatus(error.message || "Không tải được cài đặt từ backend, đang dùng cấu hình mặc định tạm thời.");
      notifyError(error.message || "Không tải được cài đặt.", "Tải cài đặt thất bại");
    }
  };

  useEffect(() => { loadSettings(); }, []);

  const saveSettings = async () => {
    try {
      await settingsGatewayApi.saveSettings(settings);
      notifySuccess("Đã lưu cài đặt hệ thống.", "Lưu cài đặt thành công");
    } catch (error) {
      notifyError(error.message || "Không lưu được cài đặt.", "Lưu cài đặt thất bại");
    }
  };

  const restoreDefaults = async () => {
    try {
      await settingsGatewayApi.restoreDefaults();
      setSettings(DEFAULT_SETTINGS);
      notifySuccess("Đã khôi phục cài đặt mặc định.", "Khôi phục thành công");
    } catch (error) {
      setSettings(DEFAULT_SETTINGS);
      notifyError(error.message || "Không gọi được backend restore, đã áp cấu hình mặc định trên giao diện.", "Khôi phục cài đặt");
    }
  };

  const testIntegration = async (integrationId) => {
    try {
      await settingsGatewayApi.testIntegration(integrationId);
      notifySuccess(`Kết nối ${integrationId} hoạt động bình thường.`, "Kiểm tra tích hợp");
    } catch (error) {
      notifyError(error.message || `Không test được ${integrationId}.`, "Kiểm tra tích hợp thất bại");
    }
  };

  return (
    <div className="admin-workspace">
      <section className="admin-workspace__hero">
        <div className="admin-workspace__heading">
          <div className="admin-workspace__eyebrow">System Configuration</div>
          <h1 className="admin-workspace__title">Thiết lập hệ thống</h1>
          <p className="admin-workspace__subtitle">Màn setting được tinh gọn lại thành các khối cấu hình có thể đọc nhanh, chỉnh nhanh và kiểm tra tích hợp ngay trong cùng một trang.</p>
        </div>
        <div className="admin-workspace__actions">
          <button className="admin-btn admin-btn--ghost" type="button" onClick={loadSettings}>Tải lại cấu hình</button>
          <button className="admin-btn admin-btn--primary" type="button" onClick={saveSettings}>Lưu cài đặt</button>
        </div>
      </section>

      {status && <div className="admin-alert">{status}</div>}

      <section className="admin-stats">
        <div className="admin-stat"><div className="admin-stat__label">Tên hệ thống</div><div className="admin-stat__value" style={{ fontSize: 24 }}>{settings.systemName}</div><div className="admin-stat__meta">Brand hiển thị trong admin</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Mini chat</div><div className="admin-stat__value">{settings.enableMiniChat ? "ON" : "OFF"}</div><div className="admin-stat__meta">Widget trợ lý trong admin</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Maintenance</div><div className="admin-stat__value">{settings.maintenanceMode ? "ON" : "OFF"}</div><div className="admin-stat__meta">Chế độ bảo trì hệ thống</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Integrations</div><div className="admin-stat__value">{settings.integrations?.length || 0}</div><div className="admin-stat__meta">Nguồn tích hợp khả dụng</div></div>
      </section>

      <section className="admin-grid admin-grid--equal">
        <div className="admin-card admin-card--pad">
          <h2 className="admin-card__title" style={{ marginBottom: 16 }}>Cấu hình chung</h2>
          <div className="admin-form-grid admin-form-grid--2">
            <div className="admin-field"><label>Tên hệ thống</label><input className="admin-input" value={settings.systemName} onChange={(event) => setSettings((current) => ({ ...current, systemName: event.target.value }))} /></div>
            <div className="admin-field"><label>Email hỗ trợ</label><input className="admin-input" value={settings.supportEmail} onChange={(event) => setSettings((current) => ({ ...current, supportEmail: event.target.value }))} /></div>
            <div className="admin-field"><label>Đối tượng mặc định</label><select className="admin-select" value={settings.defaultAudience} onChange={(event) => setSettings((current) => ({ ...current, defaultAudience: event.target.value }))}><option value="public">public</option><option value="internal">internal</option><option value="student">student</option></select></div>
          </div>
          <div className="admin-switch-list" style={{ marginTop: 18 }}>
            <label className="admin-switch-row"><span>Chế độ bảo trì</span><input type="checkbox" checked={Boolean(settings.maintenanceMode)} onChange={(event) => setSettings((current) => ({ ...current, maintenanceMode: event.target.checked }))} /></label>
            <label className="admin-switch-row"><span>Bật mini chat trong admin</span><input type="checkbox" checked={Boolean(settings.enableMiniChat)} onChange={(event) => setSettings((current) => ({ ...current, enableMiniChat: event.target.checked }))} /></label>
          </div>
          <div className="admin-actions-bar">
            <div className="admin-actions-bar__left"><button type="button" className="admin-btn admin-btn--danger" onClick={restoreDefaults}>Khôi phục mặc định</button></div>
            <div className="admin-actions-bar__right"><button type="button" className="admin-btn admin-btn--primary" onClick={saveSettings}>Lưu thay đổi</button></div>
          </div>
        </div>

        <div className="admin-card admin-card--pad admin-card--soft">
          <div className="admin-workspace__eyebrow">Integrations</div>
          <h2 className="admin-card__title" style={{ marginBottom: 12 }}>Tích hợp hệ thống</h2>
          <div className="admin-mini-list">
            {(settings.integrations || []).map((item) => (
              <div className="admin-mini-item" key={item.id}>
                <div>
                  <h4>{item.name}</h4>
                  <p className="admin-muted">{item.id}</p>
                </div>
                <div className="admin-actions-bar__right">
                  <span className={`admin-pill admin-pill--${item.enabled ? "green" : "gray"}`}>{item.enabled ? "Enabled" : "Disabled"}</span>
                  <button type="button" className="admin-btn admin-btn--ghost" onClick={() => testIntegration(item.id)}>Test</button>
                </div>
              </div>
            ))}
          </div>
        </div>
      </section>
    </div>
  );
}

export default AdminSetting;
