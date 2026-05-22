/* eslint-disable react-hooks/set-state-in-effect */
import React, { useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import { mapApi } from "../../../../../services/api";
import { mapGatewayApi } from "../../../../../services/adminGateway";
import { notifyError, notifyInfo, notifySuccess, notifyWarning } from "../../../../../utils/feedback";
import "../AdminWorkspace.css";

const normalizeText = (value) => String(value || "").trim().toLowerCase();
const formatDistance = (value) => {
  const distance = Number(value);
  if (!Number.isFinite(distance)) return "Đang cập nhật";
  return distance >= 1000 ? `${(distance / 1000).toFixed(2)} km` : `${Math.round(distance)} m`;
};
const EMPTY_NODE = { id: "", name: "", type: "ROOM", lat: "", lng: "", description: "", isRoutable: true };
const EMPTY_EDGE = { id: "", fromNodeId: "", toNodeId: "", distanceMeters: 0, weight: 1, name: "", restricted: false, restrictionReason: "" };
const toneForNodeType = (type) => {
  switch (String(type || "").toUpperCase()) {
    case "ROOM": return "blue";
    case "STAIR": return "orange";
    case "CORRIDOR": return "gray";
    case "POI": return "purple";
    default: return "gray";
  }
};

const SearchIcon = () => (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
    <circle cx="11" cy="11" r="7" />
    <line x1="21" y1="21" x2="16.65" y2="16.65" />
  </svg>
);

const AdminMapsAndPathwaysConnectedFixed = () => {
  const [nodes, setNodes] = useState([]);
  const [edges, setEdges] = useState([]);
  const [dataset, setDataset] = useState(null);
  const [query, setQuery] = useState("");
  const [selectedNodeId, setSelectedNodeId] = useState("");
  const [status, setStatus] = useState("");
  const [nodeForm, setNodeForm] = useState(EMPTY_NODE);
  const [edgeForm, setEdgeForm] = useState(EMPTY_EDGE);

  const loadData = async () => {
    try {
      const [nodeResult, edgeResult, datasetResult] = await Promise.all([mapApi.nodes(), mapApi.edges(), mapApi.dataset()]);
      const mergedNodes = mapGatewayApi.mergeNodes(Array.isArray(nodeResult) ? nodeResult : []);
      const mergedEdges = mapGatewayApi.mergeEdges(Array.isArray(edgeResult) ? edgeResult : []);
      setNodes(mergedNodes);
      setEdges(mergedEdges);
      setDataset(datasetResult);
      setSelectedNodeId((current) => current || mergedNodes[0]?.id || "");
      setStatus("");
      notifyInfo(`Đã nạp ${mergedNodes.length} node và ${mergedEdges.length} tuyến.`, "Bản đồ quản trị");
    } catch (error) {
      const message = error.message || "Không tải được bản đồ.";
      setStatus(message);
      notifyError(message, "Tải dữ liệu bản đồ thất bại");
    }
  };

  useEffect(() => { loadData(); }, []);

  const filteredNodes = useMemo(() => {
    const needle = normalizeText(query);
    return nodes.filter((node) => !needle || normalizeText(`${node.id} ${node.name} ${node.type} ${node.description}`).includes(needle)).slice(0, 24);
  }, [nodes, query]);

  const selectedNode = useMemo(
    () => filteredNodes.find((node) => String(node.id) === String(selectedNodeId)) || nodes.find((node) => String(node.id) === String(selectedNodeId)) || null,
    [filteredNodes, nodes, selectedNodeId],
  );

  useEffect(() => {
    if (selectedNode) {
      setNodeForm({ ...EMPTY_NODE, ...selectedNode, lat: selectedNode.lat ?? "", lng: selectedNode.lng ?? "" });
    }
  }, [selectedNode]);

  const selectedNodeEdges = useMemo(() => edges.filter((edge) => String(edge.fromNodeId) === String(selectedNode?.id) || String(edge.toNodeId) === String(selectedNode?.id)).slice(0, 10), [edges, selectedNode]);

  const visibleCampusCount = dataset?.counts?.visibleCampus ?? dataset?.layers?.visibleCampus?.features?.length ?? 0;
  const hiddenPointsCount = dataset?.counts?.hiddenPoints ?? dataset?.layers?.hiddenPoints?.features?.length ?? 0;

  const saveNode = async () => {
    if (!nodeForm.id.trim() || !nodeForm.name.trim()) {
      notifyWarning("Vui lòng nhập mã node và tên node.", "Thiếu dữ liệu node");
      return;
    }
    const saved = await mapGatewayApi.saveNode({ ...nodeForm, lat: Number(nodeForm.lat) || 0, lng: Number(nodeForm.lng) || 0 });
    setNodes((current) => {
      const index = current.findIndex((item) => String(item.id) === String(saved.id));
      if (index >= 0) {
        const next = [...current];
        next[index] = { ...current[index], ...saved };
        return next;
      }
      return [saved, ...current];
    });
    setSelectedNodeId(saved.id);
    notifySuccess("Đã lưu node trên UI quản trị.", "Lưu node thành công");
  };

  const deleteNode = async () => {
    if (!nodeForm.id) {
      notifyWarning("Chưa chọn node để xoá.", "Chưa chọn node");
      return;
    }
    await mapGatewayApi.deleteNode(nodeForm.id);
    setNodes((current) => current.filter((item) => String(item.id) !== String(nodeForm.id)));
    setSelectedNodeId("");
    setNodeForm(EMPTY_NODE);
    notifySuccess("Đã xoá node khỏi UI quản trị.", "Xoá node thành công");
  };

  const saveEdge = async () => {
    if (!edgeForm.fromNodeId.trim() || !edgeForm.toNodeId.trim()) {
      notifyWarning("Vui lòng nhập node đầu và node cuối cho tuyến.", "Thiếu dữ liệu tuyến");
      return;
    }
    const saved = await mapGatewayApi.saveEdge({
      ...edgeForm,
      distanceMeters: Number(edgeForm.distanceMeters) || 0,
      weight: Number(edgeForm.weight) || 1,
      restricted: Boolean(edgeForm.restricted),
      restrictionReason: edgeForm.restrictionReason || null,
    });
    setEdges((current) => {
      const index = current.findIndex((item) => String(item.id) === String(saved.id));
      if (index >= 0) {
        const next = [...current];
        next[index] = { ...current[index], ...saved };
        return next;
      }
      return [saved, ...current];
    });
    setEdgeForm({ ...EMPTY_EDGE, fromNodeId: nodeForm.id || edgeForm.fromNodeId });
    notifySuccess("Đã lưu tuyến đường trên UI quản trị.", "Lưu tuyến thành công");
  };

  const deleteEdge = async () => {
    if (!edgeForm.id) {
      notifyWarning("Hãy chọn hoặc nhập mã tuyến để xoá.", "Chưa chọn tuyến");
      return;
    }
    await mapGatewayApi.deleteEdge(edgeForm.id);
    setEdges((current) => current.filter((item) => String(item.id) !== String(edgeForm.id)));
    setEdgeForm(EMPTY_EDGE);
    notifySuccess("Đã xoá tuyến đường khỏi UI quản trị.", "Xoá tuyến thành công");
  };

  const detailRouteTarget = selectedNodeEdges[0]
    ? `/ban-do-tim-duong?start=${encodeURIComponent(selectedNodeEdges[0].fromNodeId)}&end=${encodeURIComponent(selectedNodeEdges[0].toNodeId)}`
    : selectedNode
      ? `/ban-do-tim-duong?end=${encodeURIComponent(selectedNode.id)}`
      : "/ban-do-tim-duong";

  const lookupTarget = selectedNode ? `/tra-cuu-phong-hoc?q=${encodeURIComponent(selectedNode.id)}` : "/tra-cuu-phong-hoc";

  return (
    <div className="admin-workspace">
      <section className="admin-workspace__hero">
        <div className="admin-workspace__heading">
          <div className="admin-workspace__eyebrow">Campus Routing</div>
          <h1 className="admin-workspace__title">Bản đồ & tuyến đường</h1>
          <p className="admin-workspace__subtitle">
            Giao diện được làm lại theo hướng “bảng điều phối”: danh sách node dày hơn, panel chi tiết gọn và các biểu mẫu CRUD chia nhóm rõ ràng để bớt thô và dễ thao tác hơn.
          </p>
        </div>
        <div className="admin-workspace__actions">
          <button className="admin-btn admin-btn--ghost" type="button" onClick={loadData}>Đồng bộ dữ liệu</button>
          <button className="admin-btn admin-btn--primary" type="button" onClick={() => { setSelectedNodeId(""); setNodeForm(EMPTY_NODE); }}>Tạo node mới</button>
        </div>
      </section>

      <section className="admin-toolbar">
        <div className="admin-toolbar__left">
          <div className="admin-search-wrap">
            <SearchIcon />
            <input className="admin-search" value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Tìm node, tòa nhà, corridor, stair..." />
          </div>
          <div className="admin-chip-group">
            <span className="admin-chip admin-chip--active">{filteredNodes.length} node đang hiển thị</span>
            <span className="admin-chip">{mapGatewayApi.routeMap.nodes}</span>
          </div>
        </div>
        <div className="admin-toolbar__right">
          <Link className="admin-btn admin-btn--soft" to={lookupTarget}>Tra cứu phòng</Link>
          <Link className="admin-btn admin-btn--ghost" to={detailRouteTarget}>Mở route</Link>
        </div>
      </section>

      <section className="admin-stats">
        <div className="admin-stat"><div className="admin-stat__label">Tổng node</div><div className="admin-stat__value">{nodes.length}</div><div className="admin-stat__meta">Điểm bản đồ đồng bộ từ map-service</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Tổng tuyến</div><div className="admin-stat__value">{edges.length}</div><div className="admin-stat__meta">Edge dùng cho tìm đường</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Visible features</div><div className="admin-stat__value">{visibleCampusCount}</div><div className="admin-stat__meta">Feature đang hiển thị</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Hidden points</div><div className="admin-stat__value">{hiddenPointsCount}</div><div className="admin-stat__meta">Điểm ẩn / hỗ trợ</div></div>
      </section>

      {status && <div className="admin-alert">{status}</div>}

      <section className="admin-grid">
        <div className="admin-card">
          <div className="admin-card__header">
            <div>
              <h2 className="admin-card__title">Danh sách node</h2>
              <p className="admin-card__subtitle">Hiển thị gọn theo 3 lớp thông tin: tên node, mã node và loại node.</p>
            </div>
          </div>
          <div className="admin-list-table">
            <div className="admin-list-table__head" style={{ gridTemplateColumns: "minmax(0,2.2fr) 130px 160px 130px" }}>
              <div>Node</div>
              <div>Loại</div>
              <div>Tọa độ</div>
              <div>Kết nối</div>
            </div>
            <div className="admin-list-table__body admin-table-scroll">
              {filteredNodes.map((node) => {
                const connected = edges.filter((edge) => String(edge.fromNodeId) === String(node.id) || String(edge.toNodeId) === String(node.id)).length;
                return (
                  <button
                    type="button"
                    className={`admin-list-table__row ${String(selectedNodeId) === String(node.id) ? "is-selected" : ""}`}
                    key={node.id}
                    style={{ gridTemplateColumns: "minmax(0,2.2fr) 130px 160px 130px" }}
                    onClick={() => setSelectedNodeId(node.id)}
                  >
                    <div>
                      <div className="admin-row-title">{node.name || node.id}</div>
                      <div className="admin-row-subtitle">{node.id} • {node.description || "Không có mô tả"}</div>
                    </div>
                    <div><span className={`admin-pill admin-pill--${toneForNodeType(node.type)}`}>{node.type || "UNKNOWN"}</span></div>
                    <div className="admin-muted">{node.lat}, {node.lng}</div>
                    <div className="admin-muted">{connected} tuyến</div>
                  </button>
                );
              })}
              {!filteredNodes.length && <div className="admin-empty">Không tìm thấy node phù hợp.</div>}
            </div>
          </div>
        </div>

        <div className="admin-detail">
          <div className="admin-card admin-card--pad admin-card--soft">
            <div className="admin-workspace__eyebrow">Node inspector</div>
            <h2 className="admin-card__title" style={{ marginBottom: 8 }}>{selectedNode?.name || "Chưa chọn node"}</h2>
            <p className="admin-card__subtitle" style={{ marginTop: 0 }}>{selectedNode?.description || "Chọn node bên trái để xem trạng thái route, tọa độ và các tuyến liên kết."}</p>
            <div className="admin-kv" style={{ marginTop: 16 }}>
              <div className="admin-kv__row"><span className="admin-kv__label">Node ID</span><span className="admin-kv__value">{selectedNode?.id || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Loại</span><span className="admin-kv__value">{selectedNode?.type || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Tọa độ</span><span className="admin-kv__value">{selectedNode ? `${selectedNode.lat}, ${selectedNode.lng}` : "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Route</span><span className="admin-kv__value">{selectedNode ? (selectedNode.isRoutable ? "Routable" : "Reference") : "-"}</span></div>
            </div>
          </div>

          <div className="admin-card admin-card--pad">
            <h3 className="admin-card__title" style={{ marginBottom: 12 }}>Tuyến liên quan</h3>
            <div className="admin-mini-list">
              {selectedNodeEdges.map((edge) => (
                <button
                  className="admin-mini-item"
                  key={edge.id}
                  type="button"
                  onClick={() => setEdgeForm({ ...EMPTY_EDGE, ...edge, restricted: Boolean(edge.restricted), restrictionReason: edge.restrictionReason || "" })}
                >
                  <div>
                    <h4>{edge.name || edge.id}</h4>
                    <p className="admin-muted">{edge.fromNodeId} → {edge.toNodeId}</p>
                    {edge.restricted && <p className="admin-muted">Đang chặn: {edge.restrictionReason || "Chưa nhập lý do"}</p>}
                  </div>
                  <span className={`admin-pill admin-pill--${edge.restricted ? "red" : "gray"}`}>{edge.restricted ? "Đang chặn" : formatDistance(edge.distanceMeters)}</span>
                </button>
              ))}
              {!selectedNodeEdges.length && <div className="admin-empty" style={{ paddingInline: 0 }}>Node này chưa có tuyến liên kết hiển thị.</div>}
            </div>
          </div>
        </div>
      </section>

      <section className="admin-grid admin-grid--equal" style={{ marginTop: 18 }}>
        <div className="admin-card admin-card--pad">
          <div style={{ display: "flex", justifyContent: "space-between", gap: 12, alignItems: "flex-start", marginBottom: 18, flexWrap: "wrap" }}>
            <div>
              <h2 className="admin-card__title">CRUD node bản đồ</h2>
              <p className="admin-card__subtitle">Node form được gom lại theo nhóm dữ liệu cốt lõi và trạng thái tham gia route.</p>
            </div>
            <span className="admin-chip">{mapGatewayApi.routeMap.nodes}</span>
          </div>
          <div className="admin-form-grid">
            <div className="admin-field"><label>Node ID</label><input className="admin-input" value={nodeForm.id} onChange={(event) => setNodeForm((current) => ({ ...current, id: event.target.value }))} /></div>
            <div className="admin-field"><label>Tên node</label><input className="admin-input" value={nodeForm.name} onChange={(event) => setNodeForm((current) => ({ ...current, name: event.target.value }))} /></div>
            <div className="admin-field"><label>Loại</label><select className="admin-select" value={nodeForm.type} onChange={(event) => setNodeForm((current) => ({ ...current, type: event.target.value }))}><option value="ROOM">ROOM</option><option value="CORRIDOR">CORRIDOR</option><option value="STAIR">STAIR</option><option value="POI">POI</option></select></div>
            <div className="admin-field"><label>Lat</label><input className="admin-input" value={nodeForm.lat} onChange={(event) => setNodeForm((current) => ({ ...current, lat: event.target.value }))} /></div>
            <div className="admin-field"><label>Lng</label><input className="admin-input" value={nodeForm.lng} onChange={(event) => setNodeForm((current) => ({ ...current, lng: event.target.value }))} /></div>
            <div className="admin-field"><label>Tham gia route</label><select className="admin-select" value={String(nodeForm.isRoutable)} onChange={(event) => setNodeForm((current) => ({ ...current, isRoutable: event.target.value === "true" }))}><option value="true">true</option><option value="false">false</option></select></div>
          </div>
          <div className="admin-field" style={{ marginTop: 16 }}><label>Mô tả</label><textarea className="admin-textarea" value={nodeForm.description} onChange={(event) => setNodeForm((current) => ({ ...current, description: event.target.value }))} /></div>
          <div className="admin-actions-bar">
            <div className="admin-actions-bar__left"><button type="button" className="admin-btn admin-btn--ghost" onClick={loadData}>Đồng bộ lại</button></div>
            <div className="admin-actions-bar__right"><button type="button" className="admin-btn admin-btn--primary" onClick={saveNode}>Lưu node</button><button type="button" className="admin-btn admin-btn--danger" onClick={deleteNode}>Xoá node</button></div>
          </div>
        </div>

        <div className="admin-card admin-card--pad">
          <div style={{ display: "flex", justifyContent: "space-between", gap: 12, alignItems: "flex-start", marginBottom: 18, flexWrap: "wrap" }}>
            <div>
              <h2 className="admin-card__title">CRUD tuyến / edge</h2>
              <p className="admin-card__subtitle">Form tuyến được làm gọn để giảm cảm giác thô và dễ nhập liệu hơn.</p>
            </div>
            <span className="admin-chip">{mapGatewayApi.routeMap.edges}</span>
          </div>
          <div className="admin-form-grid">
            <div className="admin-field"><label>Mã tuyến</label><input className="admin-input" value={edgeForm.id} onChange={(event) => setEdgeForm((current) => ({ ...current, id: event.target.value }))} /></div>
            <div className="admin-field"><label>Node đầu</label><input className="admin-input" value={edgeForm.fromNodeId} onChange={(event) => setEdgeForm((current) => ({ ...current, fromNodeId: event.target.value }))} /></div>
            <div className="admin-field"><label>Node cuối</label><input className="admin-input" value={edgeForm.toNodeId} onChange={(event) => setEdgeForm((current) => ({ ...current, toNodeId: event.target.value }))} /></div>
            <div className="admin-field"><label>Khoảng cách (m)</label><input className="admin-input" value={edgeForm.distanceMeters} onChange={(event) => setEdgeForm((current) => ({ ...current, distanceMeters: event.target.value }))} /></div>
            <div className="admin-field"><label>Weight</label><input className="admin-input" value={edgeForm.weight} onChange={(event) => setEdgeForm((current) => ({ ...current, weight: event.target.value }))} /></div>
            <div className="admin-field"><label>Tên tuyến</label><input className="admin-input" value={edgeForm.name} onChange={(event) => setEdgeForm((current) => ({ ...current, name: event.target.value }))} /></div>
            <div className="admin-field"><label>Chặn lối đi</label><select className="admin-select" value={String(Boolean(edgeForm.restricted))} onChange={(event) => setEdgeForm((current) => ({ ...current, restricted: event.target.value === "true" }))}><option value="false">Không chặn</option><option value="true">Đang chặn</option></select></div>
            <div className="admin-field"><label>Lý do chặn</label><input className="admin-input" value={edgeForm.restrictionReason || ""} onChange={(event) => setEdgeForm((current) => ({ ...current, restrictionReason: event.target.value }))} placeholder="Ví dụ: Đang sửa chữa lối đi" /></div>
          </div>
          <div className="admin-actions-bar">
            <div className="admin-actions-bar__left" />
            <div className="admin-actions-bar__right"><button type="button" className="admin-btn admin-btn--primary" onClick={saveEdge}>Lưu tuyến</button><button type="button" className="admin-btn admin-btn--danger" onClick={deleteEdge}>Xoá tuyến</button></div>
          </div>
        </div>
      </section>
    </div>
  );
};

export default AdminMapsAndPathwaysConnectedFixed;
