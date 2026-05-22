/* eslint-disable react-hooks/set-state-in-effect */
import React, { useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import { mapApi, scheduleApi } from "../../../../../services/api";
import { mapGatewayApi } from "../../../../../services/adminGateway";
import { notifyError, notifyInfo, notifySuccess, notifyWarning } from "../../../../../utils/feedback";
import "../AdminWorkspace.css";

const normalizeText = (value) => String(value || "").trim().toLowerCase();
const getBuildingCode = (node) => {
  const source = String(node?.id || node?.name || "");
  const match = source.match(/[A-Z]{1,3}\d+/i);
  return match ? match[0].toUpperCase() : "Khác";
};
const getStatusTone = (status) => {
  switch (String(status || "").toUpperCase()) {
    case "BUSY": return "orange";
    case "AVAILABLE":
    case "FREE":
    case "EMPTY": return "green";
    default: return "gray";
  }
};
const EMPTY_FORM = { id: "", name: "", type: "ROOM", description: "", lat: "", lng: "", roomStatus: "NO_SCHEDULE", buildingCode: "" };

const SearchIcon = () => (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
    <circle cx="11" cy="11" r="7" />
    <line x1="21" y1="21" x2="16.65" y2="16.65" />
  </svg>
);

const AdminPoiAndRoomsConnectedFixed = () => {
  const [nodes, setNodes] = useState([]);
  const [roomStatuses, setRoomStatuses] = useState([]);
  const [query, setQuery] = useState("");
  const [selectedNodeId, setSelectedNodeId] = useState("");
  const [status, setStatus] = useState("");
  const [form, setForm] = useState(EMPTY_FORM);

  const loadData = async () => {
    try {
      const [nodeResult, roomStatusResult] = await Promise.all([mapApi.nodes(), scheduleApi.roomStatuses()]);
      const mergedNodes = mapGatewayApi.mergeNodes(Array.isArray(nodeResult) ? nodeResult : []);
      setNodes(mergedNodes);
      setRoomStatuses(Array.isArray(roomStatusResult) ? roomStatusResult : []);
      setSelectedNodeId((current) => current || mergedNodes[0]?.id || "");
      setStatus("");
      notifyInfo(`Đã nạp ${mergedNodes.length} POI / phòng.`, "POI & phòng học");
    } catch (error) {
      const message = error.message || "Không tải được POI/phòng.";
      setStatus(message);
      notifyError(message, "Tải POI / phòng thất bại");
    }
  };

  useEffect(() => { loadData(); }, []);

  const roomStatusById = useMemo(() => new Map(roomStatuses.map((item) => [String(item.roomIdFromMap), item])), [roomStatuses]);

  const rows = useMemo(() => {
    const needle = normalizeText(query);
    return nodes
      .filter((node) => !needle || normalizeText(`${node.id} ${node.name} ${node.type} ${node.description}`).includes(needle))
      .slice(0, 28)
      .map((node) => ({ ...node, roomStatus: roomStatusById.get(String(node.id)), buildingCode: getBuildingCode(node) }));
  }, [nodes, query, roomStatusById]);

  const selectedNode = useMemo(() => rows.find((node) => String(node.id) === String(selectedNodeId)) || nodes.find((node) => String(node.id) === String(selectedNodeId)) || null, [nodes, rows, selectedNodeId]);

  useEffect(() => {
    if (selectedNode) {
      setForm({
        id: selectedNode.id || "",
        name: selectedNode.name || "",
        type: selectedNode.type || "ROOM",
        description: selectedNode.description || "",
        lat: selectedNode.lat ?? "",
        lng: selectedNode.lng ?? "",
        roomStatus: selectedNode.roomStatus?.status || "NO_SCHEDULE",
        buildingCode: getBuildingCode(selectedNode),
      });
    } else {
      setForm(EMPTY_FORM);
    }
  }, [selectedNode]);

  const buildingCards = useMemo(() => {
    const grouped = new Map();
    nodes.forEach((node) => {
      const buildingCode = getBuildingCode(node);
      const current = grouped.get(buildingCode) || { buildingCode, rooms: 0, pois: 0 };
      current.rooms += 1;
      if (normalizeText(node.type).includes("poi")) current.pois += 1;
      grouped.set(buildingCode, current);
    });
    return Array.from(grouped.values()).sort((left, right) => right.rooms - left.rooms).slice(0, 6);
  }, [nodes]);

  const savePoiRoom = async () => {
    if (!form.id.trim() || !form.name.trim()) {
      notifyWarning("Vui lòng nhập mã và tên POI / phòng.", "Thiếu dữ liệu");
      return;
    }
    await mapGatewayApi.savePoiRoom({ ...form, lat: Number(form.lat) || 0, lng: Number(form.lng) || 0 });
    setNodes((current) => {
      const index = current.findIndex((item) => String(item.id) === String(form.id));
      const nextNode = { ...selectedNode, id: form.id, name: form.name, type: form.type, description: form.description, lat: Number(form.lat) || 0, lng: Number(form.lng) || 0 };
      if (index >= 0) {
        const next = [...current];
        next[index] = nextNode;
        return next;
      }
      return [nextNode, ...current];
    });
    setSelectedNodeId(form.id);
    notifySuccess("Đã lưu POI / phòng qua backend map-service.", "Lưu thành công");
  };

  const deletePoiRoom = async () => {
    if (!form.id) {
      notifyWarning("Chưa chọn POI / phòng để xoá.", "Chưa chọn dữ liệu");
      return;
    }
    await mapGatewayApi.deletePoiRoom(form.id);
    setNodes((current) => current.filter((item) => String(item.id) !== String(form.id)));
    setSelectedNodeId("");
    setForm(EMPTY_FORM);
    notifySuccess("Đã xoá POI / phòng qua backend map-service.", "Xoá thành công");
  };

  const lookupTarget = selectedNode ? `/tra-cuu-phong-hoc?q=${encodeURIComponent(selectedNode.id)}` : "/tra-cuu-phong-hoc";
  const mapTarget = selectedNode ? `/ban-do-tim-duong?end=${encodeURIComponent(selectedNode.id)}` : "/ban-do-tim-duong";

  return (
    <div className="admin-workspace">
      <section className="admin-workspace__hero">
        <div className="admin-workspace__heading">
          <div className="admin-workspace__eyebrow">Room Finder</div>
          <h1 className="admin-workspace__title">POI & phòng học</h1>
          <p className="admin-workspace__subtitle">
            Trang này được nén lại để giảm khoảng trắng thừa: danh sách phòng hiển thị dày hơn, panel chi tiết rõ hơn và khu CRUD không còn cảm giác thô.
          </p>
        </div>
        <div className="admin-workspace__actions">
          <button className="admin-btn admin-btn--ghost" type="button" onClick={loadData}>Đồng bộ lại</button>
          <button className="admin-btn admin-btn--primary" type="button" onClick={() => { setSelectedNodeId(""); setForm(EMPTY_FORM); }}>Tạo mục mới</button>
        </div>
      </section>

      <section className="admin-toolbar">
        <div className="admin-toolbar__left">
          <div className="admin-search-wrap">
            <SearchIcon />
            <input className="admin-search" value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Tìm phòng, POI, mã phòng, tòa nhà..." />
          </div>
          <div className="admin-chip-group">
            <span className="admin-chip admin-chip--active">{rows.length} mục đang hiển thị</span>
            <span className="admin-chip">{mapGatewayApi.routeMap.poiRooms}</span>
          </div>
        </div>
        <div className="admin-toolbar__right">
          <Link className="admin-btn admin-btn--soft" to={lookupTarget}>Tra cứu phòng</Link>
          <Link className="admin-btn admin-btn--ghost" to={mapTarget}>Mở trên bản đồ</Link>
        </div>
      </section>

      <section className="admin-stats">
        <div className="admin-stat"><div className="admin-stat__label">Tổng node</div><div className="admin-stat__value">{nodes.length}</div><div className="admin-stat__meta">Nguồn map-service</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Trạng thái phòng</div><div className="admin-stat__value">{roomStatuses.length}</div><div className="admin-stat__meta">Đồng bộ từ schedule-service</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Tòa nhà nổi bật</div><div className="admin-stat__value">{buildingCards.length}</div><div className="admin-stat__meta">Nhóm theo building code</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Đang xem</div><div className="admin-stat__value">{rows.length}</div><div className="admin-stat__meta">Kết quả sau lọc nhanh</div></div>
      </section>

      {status && <div className="admin-alert">{status}</div>}

      <section className="admin-grid">
        <div className="admin-card">
          <div className="admin-card__header">
            <div>
              <h2 className="admin-card__title">Danh sách POI / phòng</h2>
              <p className="admin-card__subtitle">Dồn thông tin thành các hàng gọn: tên, mã, tọa độ và trạng thái hôm nay.</p>
            </div>
          </div>
          <div className="admin-list-table">
            <div className="admin-list-table__head" style={{ gridTemplateColumns: "minmax(0,2.3fr) 170px 130px 120px" }}>
              <div>POI / phòng</div>
              <div>Tọa độ</div>
              <div>Trạng thái</div>
              <div>Tòa nhà</div>
            </div>
            <div className="admin-list-table__body admin-table-scroll">
              {rows.map((node) => {
                const roomStatus = node.roomStatus?.status || "NO_SCHEDULE";
                return (
                  <button
                    type="button"
                    className={`admin-list-table__row ${String(selectedNodeId) === String(node.id) ? "is-selected" : ""}`}
                    key={node.id}
                    style={{ gridTemplateColumns: "minmax(0,2.3fr) 170px 130px 120px" }}
                    onClick={() => setSelectedNodeId(node.id)}
                  >
                    <div>
                      <div className="admin-row-title">{node.name || node.id}</div>
                      <div className="admin-row-subtitle">{node.id} • {node.type || "UNKNOWN"} • {node.description || "Không có mô tả"}</div>
                    </div>
                    <div className="admin-muted">{node.lat}, {node.lng}</div>
                    <div><span className={`admin-pill admin-pill--${getStatusTone(roomStatus)}`}>{roomStatus}</span></div>
                    <div className="admin-muted">{node.buildingCode}</div>
                  </button>
                );
              })}
              {!rows.length && <div className="admin-empty">Không tìm thấy POI / phòng phù hợp.</div>}
            </div>
          </div>
        </div>

        <div className="admin-detail">
          <div className="admin-card admin-card--pad admin-card--soft">
            <div className="admin-workspace__eyebrow">Inspector</div>
            <h2 className="admin-card__title" style={{ marginBottom: 8 }}>{selectedNode?.name || "Chưa chọn thực thể"}</h2>
            <p className="admin-card__subtitle" style={{ marginTop: 0 }}>{selectedNode?.description || "Chọn một POI/phòng bên trái để xem nhanh trạng thái, tòa nhà và điều hướng."}</p>
            <div className="admin-kv" style={{ marginTop: 16 }}>
              <div className="admin-kv__row"><span className="admin-kv__label">Mã</span><span className="admin-kv__value">{selectedNode?.id || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Tọa độ</span><span className="admin-kv__value">{selectedNode ? `${selectedNode.lat}, ${selectedNode.lng}` : "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Trạng thái hôm nay</span><span className="admin-kv__value">{selectedNode?.roomStatus?.status || "NO_SCHEDULE"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Tòa nhà</span><span className="admin-kv__value">{selectedNode ? getBuildingCode(selectedNode) : "-"}</span></div>
            </div>
          </div>

          <div className="admin-card admin-card--pad">
            <h3 className="admin-card__title" style={{ marginBottom: 12 }}>Tổng hợp theo tòa</h3>
            <div className="admin-mini-list">
              {buildingCards.map((item) => (
                <div className="admin-mini-item" key={item.buildingCode}>
                  <div>
                    <h4>{item.buildingCode}</h4>
                    <p className="admin-muted">Phòng / node</p>
                  </div>
                  <span className="admin-pill admin-pill--gray">{item.rooms} node • {item.pois} POI</span>
                </div>
              ))}
            </div>
          </div>
        </div>
      </section>

      <section className="admin-card admin-card--pad" style={{ marginTop: 18 }}>
        <div style={{ display: "flex", justifyContent: "space-between", gap: 12, alignItems: "flex-start", marginBottom: 18, flexWrap: "wrap" }}>
          <div>
            <h2 className="admin-card__title">CRUD POI / phòng học</h2>
            <p className="admin-card__subtitle">Biểu mẫu được nhóm lại theo dữ liệu lõi để thao tác nhanh và nhìn chuyên nghiệp hơn.</p>
          </div>
          <span className="admin-chip">Backend map-service</span>
        </div>

        <div className="admin-form-grid">
          <div className="admin-field"><label>ID</label><input className="admin-input" value={form.id} onChange={(event) => setForm((current) => ({ ...current, id: event.target.value }))} /></div>
          <div className="admin-field"><label>Tên hiển thị</label><input className="admin-input" value={form.name} onChange={(event) => setForm((current) => ({ ...current, name: event.target.value }))} /></div>
          <div className="admin-field"><label>Loại</label><select className="admin-select" value={form.type} onChange={(event) => setForm((current) => ({ ...current, type: event.target.value }))}><option value="ROOM">ROOM</option><option value="POI">POI</option><option value="OFFICE">OFFICE</option><option value="SERVICE">SERVICE</option></select></div>
          <div className="admin-field"><label>Lat</label><input className="admin-input" value={form.lat} onChange={(event) => setForm((current) => ({ ...current, lat: event.target.value }))} /></div>
          <div className="admin-field"><label>Lng</label><input className="admin-input" value={form.lng} onChange={(event) => setForm((current) => ({ ...current, lng: event.target.value }))} /></div>
          <div className="admin-field"><label>Trạng thái phòng</label><input className="admin-input" value={form.roomStatus} onChange={(event) => setForm((current) => ({ ...current, roomStatus: event.target.value }))} /></div>
        </div>
        <div className="admin-field" style={{ marginTop: 16 }}><label>Mô tả</label><textarea className="admin-textarea" value={form.description} onChange={(event) => setForm((current) => ({ ...current, description: event.target.value }))} /></div>
        <div className="admin-actions-bar">
          <div className="admin-actions-bar__left"><button type="button" className="admin-btn admin-btn--ghost" onClick={loadData}>Đồng bộ lại</button></div>
          <div className="admin-actions-bar__right"><button type="button" className="admin-btn admin-btn--primary" onClick={savePoiRoom}>Lưu POI / phòng</button><button type="button" className="admin-btn admin-btn--danger" onClick={deletePoiRoom}>Xoá</button></div>
        </div>
      </section>
    </div>
  );
};

export default AdminPoiAndRoomsConnectedFixed;
