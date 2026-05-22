/* eslint-disable react-hooks/set-state-in-effect */
import React, { useEffect, useMemo, useRef, useState } from "react";
import L from "leaflet";
import "leaflet/dist/leaflet.css";
import { Link, useSearchParams } from "react-router-dom";
import { mapApi } from "../../../../../services/api";
import { notifyError, notifyInfo } from "../../../../../utils/feedback";
import { getStoredUser } from "../../../../../utils/auth";
import {
  SLOT_DEFINITIONS,
  buildLookupMapRooms,
  buildPersonalizedRoomPlan,
  filterRoomsByQuery,
  getEligibleTeachingRooms,
} from "../../../../../utils/personalizedRoomLookup";
import { getBuildingCode, getNodeId, getNodeName, getNodeProperties } from "../../../../../utils/placeLabel";
import "./RoomLookupResultsSection.css";

const DEFAULT_CENTER = [10.9804, 106.6747];

const toArray = (value) => {
  if (Array.isArray(value)) return value;
  return value && typeof value === "object" ? Object.values(value) : [];
};

const toLatLng = (node) => {
  const lat = Number(node?.lat ?? node?.Lat);
  const lng = Number(node?.lng ?? node?.Lng);
  return Number.isFinite(lat) && Number.isFinite(lng) ? [lat, lng] : null;
};

const getFunctionText = (node) => {
  const properties = getNodeProperties(node);
  return String(properties.chuc_nang || properties.function || properties.description || "").trim();
};

const mapFeatureToRoomNode = (feature) => {
  const properties = feature?.properties || {};
  const coordinates = feature?.geometry?.coordinates;
  const lng = Number(Array.isArray(coordinates) ? coordinates[0] : null);
  const lat = Number(Array.isArray(coordinates) ? coordinates[1] : null);
  const roomName = String(
    properties.parsed_from_name
    || properties.name
    || feature?.id
    || "",
  ).trim();

  if (!roomName || !Number.isFinite(lat) || !Number.isFinite(lng)) {
    return null;
  }

  return {
    id: roomName.replace(/\./g, "-"),
    name: roomName.replace(/\./g, "-"),
    type: String(properties.type || "ROOM"),
    lat,
    lng,
    description: properties.chuc_nang || properties.description || "",
    properties,
  };
};

const RoomLookupResultsSectionConnected = () => {
  const [searchParams] = useSearchParams();
  const [nodes, setNodes] = useState([]);
  const [dataset, setDataset] = useState(null);
  const [status, setStatus] = useState("");
  const [query, setQuery] = useState(() => searchParams.get("q") || "");
  const [selectedDate, setSelectedDate] = useState("");
  const [selectedRoomId, setSelectedRoomId] = useState("");
  const mapElementRef = useRef(null);
  const leafletMapRef = useRef(null);
  const markerLayerRef = useRef(null);
  const user = getStoredUser();

  useEffect(() => {
    setQuery(searchParams.get("q") || "");
  }, [searchParams]);

  useEffect(() => {
    Promise.all([mapApi.nodes(), mapApi.dataset()])
      .then(([nodeResult, datasetResult]) => {
        const safeDataset = datasetResult && typeof datasetResult === "object" ? datasetResult : null;
        const safeNodes = Array.isArray(nodeResult) ? nodeResult : [];
        setNodes(safeNodes);
        setDataset(safeDataset);
        notifyInfo("Đã tải xong dữ liệu tra cứu phòng học.", "Tra cứu phòng học sẵn sàng");
      })
      .catch((error) => {
        const message = error.message || "Không tải được dữ liệu phòng học.";
        setStatus(message);
        notifyError(message, "Tải dữ liệu phòng học thất bại");
      });
  }, []);

  const featureRooms = useMemo(() => {
    const features = toArray(dataset?.layers?.hiddenPoints?.features);
    return features.map(mapFeatureToRoomNode).filter(Boolean);
  }, [dataset]);

  const roomSource = featureRooms.length ? featureRooms : nodes;
  const eligibleRooms = useMemo(() => getEligibleTeachingRooms(roomSource), [roomSource]);
  const personalizedPlan = useMemo(
    () => buildPersonalizedRoomPlan(user, eligibleRooms, { dayCount: 2 }),
    [eligibleRooms, user],
  );

  useEffect(() => {
    if (!personalizedPlan.days.length) return;
    setSelectedDate((current) => current || personalizedPlan.days[0].id);
  }, [personalizedPlan.days]);

  const selectedDay = useMemo(
    () => personalizedPlan.days.find((day) => day.id === selectedDate) || personalizedPlan.days[0] || null,
    [personalizedPlan.days, selectedDate],
  );

  const activeRoomIds = useMemo(
    () => new Set(selectedDay?.activeRoomIds || []),
    [selectedDay],
  );

  const dayEntriesBySlot = useMemo(() => {
    const safeEntries = selectedDay?.entries || [];
    return new Map(safeEntries.map((entry) => [entry.slotId, entry]));
  }, [selectedDay]);

  const personalizedRooms = useMemo(() => {
    const roomIds = new Set(personalizedPlan.rooms.map((room) => getNodeId(room)));
    return eligibleRooms.filter((room) => roomIds.has(getNodeId(room)));
  }, [eligibleRooms, personalizedPlan.rooms]);

  const mapRooms = useMemo(
    () => buildLookupMapRooms(eligibleRooms, personalizedRooms),
    [eligibleRooms, personalizedRooms],
  );

  const filteredRooms = useMemo(
    () => filterRoomsByQuery(mapRooms, query),
    [mapRooms, query],
  );

  const roomLookup = useMemo(
    () => new Map(mapRooms.map((room) => [getNodeId(room), room])),
    [mapRooms],
  );

  const highlightedRooms = useMemo(
    () => (selectedDay?.entries || []).map((entry) => roomLookup.get(entry.roomId)).filter(Boolean),
    [roomLookup, selectedDay],
  );

  useEffect(() => {
    if (!selectedDay?.entries?.length) return;
    setSelectedRoomId((current) => current || selectedDay.entries[0].roomId);
  }, [selectedDay]);

  const selectedRoom = useMemo(
    () => roomLookup.get(selectedRoomId) || highlightedRooms[0] || filteredRooms[0] || null,
    [filteredRooms, highlightedRooms, roomLookup, selectedRoomId],
  );

  useEffect(() => {
    if (!mapElementRef.current || leafletMapRef.current) return undefined;

    const map = L.map(mapElementRef.current, {
      zoomControl: true,
      scrollWheelZoom: true,
    });

    L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>',
      maxZoom: 22,
    }).addTo(map);

    map.setView(DEFAULT_CENTER, 18);
    leafletMapRef.current = map;

    const resizeTimer = window.setTimeout(() => map.invalidateSize(), 0);
    return () => {
      window.clearTimeout(resizeTimer);
      map.remove();
      leafletMapRef.current = null;
    };
  }, []);

  useEffect(() => {
    const map = leafletMapRef.current;
    if (!map) return;

    if (markerLayerRef.current) {
      markerLayerRef.current.remove();
    }

    const layer = L.layerGroup().addTo(map);
    markerLayerRef.current = layer;

    const validPoints = filteredRooms
      .map((room) => ({ room, latLng: toLatLng(room) }))
      .filter((item) => {
        if (!item.latLng) return false;
        const roomId = getNodeId(item.room);
        return activeRoomIds.has(roomId) || (selectedRoom && getNodeId(selectedRoom) === roomId);
      });

    validPoints.forEach(({ room, latLng }) => {
      const roomId = getNodeId(room);
      const isActive = activeRoomIds.has(roomId);
      const isSelected = selectedRoom && getNodeId(selectedRoom) === roomId;
      const fillColor = isSelected ? "#F97316" : "#16A34A";

      L.circleMarker(latLng, {
        radius: isSelected ? 10 : 8,
        color: "#FFFFFF",
        weight: 2,
        fillColor,
        fillOpacity: 1,
      })
        .bindTooltip(
          `${getNodeName(room)}${isActive ? " • Đang có lớp" : ""}`,
          { direction: "top", sticky: true },
        )
        .on("click", () => setSelectedRoomId(roomId))
        .addTo(layer);
    });

    if (selectedRoom) {
      const selectedLatLng = toLatLng(selectedRoom);
      if (selectedLatLng) {
        L.circle(selectedLatLng, {
          radius: 16,
          color: "#F97316",
          weight: 2,
          fillOpacity: 0.08,
        }).addTo(layer);
      }
    }

    const bounds = L.latLngBounds(validPoints.map((item) => item.latLng));
    if (bounds.isValid()) {
      map.fitBounds(bounds, { padding: [30, 30], maxZoom: selectedRoom ? 19 : 18 });
    } else {
      map.setView(DEFAULT_CENTER, 18);
    }

    map.invalidateSize();
  }, [activeRoomIds, filteredRooms, selectedRoom]);

  const profileName = personalizedPlan.profileName || user?.displayName || user?.email || user?.username || "Tài khoản TDMU";
  const activeEntries = selectedDay?.entries || [];

  return (
    <section className="room-results">
      <div className="room-results__container">
        <div className="room-results__topbar">
          <div className="room-results__summary">
            <span className="room-results__summary-count">{profileName}</span>
          </div>

          <div className="room-results__search">
            <input
              value={query}
              onChange={(event) => setQuery(event.target.value)}
              placeholder="Tìm phòng trong lịch cá nhân, ví dụ I1-202 hoặc H1"
            />
          </div>
        </div>

        {status && <p className="room-results__status">{status}</p>}

        <div className="room-results__date-strip">
          {personalizedPlan.days.map((day) => (
            <button
              key={day.id}
              type="button"
              className={`room-results__date-chip ${selectedDay?.id === day.id ? "room-results__date-chip--active" : ""}`}
              onClick={() => setSelectedDate(day.id)}
            >
              <span>{day.dayLabel}</span>
              <strong>{day.date.getDate()}/{day.date.getMonth() + 1}</strong>
            </button>
          ))}
        </div>

        <div className="room-results__layout">
          <div className="room-results__sidebar">
            <div className="room-panel room-panel--profile">
              <div className="room-panel__eyebrow">Tài khoản đang xem</div>
              <h2>{profileName}</h2>
            </div>

            <div className="room-panel">
              <div className="room-panel__heading">
                <h3>Lịch học ngày {selectedDay?.fullLabel || "--"}</h3>
                <span>{activeEntries.length}/2 phong</span>
              </div>

              <div className="room-schedule">
                {SLOT_DEFINITIONS.map((slot) => {
                  const entry = dayEntriesBySlot.get(slot.id);
                  return (
                    <div key={slot.id} className={`room-schedule__slot ${entry ? "room-schedule__slot--active" : ""}`}>
                      <div className="room-schedule__time">{slot.label}</div>
                      {entry ? (
                        <button
                          type="button"
                          className="room-schedule__entry"
                          onClick={() => setSelectedRoomId(entry.roomId)}
                        >
                          <strong>{entry.courseName}</strong>
                          <span>{entry.courseCode}</span>
                          <span>Phòng {entry.roomName}</span>
                          <span>{entry.lecturerName}</span>
                        </button>
                      ) : (
                        <div className="room-schedule__empty">
                          <strong>Không có môn học</strong>
                          <span>Khung giờ này chưa được gán phòng cho tài khoản hiện tại.</span>
                        </div>
                      )}
                    </div>
                  );
                })}
              </div>
            </div>

            <div className="room-panel">
              <div className="room-panel__heading">
                <h3>Phòng hoc trong ngay</h3>
                <span>{highlightedRooms.length} phong</span>
              </div>

              <div className="room-room-list">
                {highlightedRooms.map((room) => {
                  const roomId = getNodeId(room);
                  const roomEntry = activeEntries.find((entry) => entry.roomId === roomId);
                  return (
                    <div
                      key={roomId}
                      className={`room-room-card ${selectedRoomId === roomId ? "room-room-card--selected" : ""}`}
                    >
                      <button type="button" className="room-room-card__main" onClick={() => setSelectedRoomId(roomId)}>
                        <div className="room-room-card__top">
                          <strong>{getNodeName(room)}</strong>
                          <span className="room-room-card__badge">Node xanh</span>
                        </div>
                        <span>Tòa {getBuildingCode(room) || "--"}</span>
                        <span>{getFunctionText(room) || "Phòng hoc"}</span>
                        {roomEntry && <span>{roomEntry.startTime} - {roomEntry.endTime} • {roomEntry.courseCode}</span>}
                      </button>
                      <Link className="room-room-card__route" to={`/ban-do-tim-duong?end=${encodeURIComponent(roomId)}`}>
                        Chỉ đường riêng
                      </Link>
                    </div>
                  );
                })}

                {!highlightedRooms.length && (
                  <div className="room-room-card room-room-card--empty">
                    <strong>Không có phòng học trong ngày này</strong>
                    <span>Bạn vẫn có thể tìm phòng khác ở cột bản đồ bên phải.</span>
                  </div>
                )}
              </div>
            </div>
          </div>

          <div className="room-map-panel">
            <div className="room-map-panel__header">
              <div>
                <div className="room-panel__eyebrow">Bản đồ chỉ đường tách riêng</div>
                <h3>Map phòng học cá nhân</h3>
              </div>
              <div className="room-map-panel__legend">
                <span><i className="legend-dot legend-dot--green"></i>Phòng dang co lop</span>
                <span><i className="legend-dot legend-dot--orange"></i>Phòng dang chon</span>
              </div>
            </div>

            <div className="room-map-panel__canvas">
              <div ref={mapElementRef} className="room-map-panel__leaflet" aria-label="Bản đồ phòng học cá nhân hóa" />
            </div>

            <div className="room-map-panel__footer">
              <div className="room-map-panel__footer-copy">
                <strong>{selectedRoom ? getNodeName(selectedRoom) : "Chưa chọn phòng"}</strong>
                <span>
                  {selectedRoom
                    ? `${getFunctionText(selectedRoom) || "Phòng hoc"} • Tòa ${getBuildingCode(selectedRoom) || "--"}`
                    : "Chọn một phòng bên trái hoặc trên map để xem nhanh."}
                </span>
              </div>
              {selectedRoom && (
                <Link className="room-map-panel__footer-btn" to={`/ban-do-tim-duong?end=${encodeURIComponent(getNodeId(selectedRoom))}`}>
                  Mở trang chỉ đường
                </Link>
              )}
            </div>

            <div className="room-map-panel__search-results">
              <div className="room-panel__heading">
                <h3>Phòng tim thay</h3>
                <span>Lọc theo ô tìm kiếm</span>
              </div>

              <div className="room-map-panel__search-grid">
                {filteredRooms.slice(0, 8).map((room) => {
                  const roomId = getNodeId(room);
                  const isActive = activeRoomIds.has(roomId);
                  return (
                    <button
                      key={roomId}
                      type="button"
                      className={`room-map-panel__search-item ${selectedRoomId === roomId ? "room-map-panel__search-item--selected" : ""}`}
                      onClick={() => setSelectedRoomId(roomId)}
                    >
                      <strong>{getNodeName(room)}</strong>
                      <span>Tòa {getBuildingCode(room) || "--"}</span>
                      <span>{isActive ? "Đang có lớp trong lich ca nhan" : "Không nằm trong 2 phòng học của ngày này"}</span>
                    </button>
                  );
                })}
                {!filteredRooms.length && (
                  <div className="room-map-panel__empty">
                    Không tìm thấy phòng phù hợp với bộ lọc hiện tại.
                  </div>
                )}
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
};

export default RoomLookupResultsSectionConnected;
