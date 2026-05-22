/* eslint-disable react-hooks/set-state-in-effect */
import React, { useCallback, useEffect, useMemo, useRef, useState } from "react";
import L from "leaflet";
import "leaflet/dist/leaflet.css";
import { useSearchParams } from "react-router-dom";
import { mapApi } from "../../../../../services/api";
import { notifyError, notifyInfo, notifySuccess, notifyWarning } from "../../../../../utils/feedback";
import { buildRoomLabel, getBuildingCode, getNodeId, getNodeName, normalizeText } from "../../../../../utils/placeLabel";
import "./MapDirectionHeroSection.css";

const DEFAULT_CENTER = [10.9804, 106.6747];

const toArray = (value) => {
  if (Array.isArray(value)) return value;
  return value && typeof value === "object" ? Object.values(value) : [];
};

const toNumber = (value) => {
  const number = Number(value);
  return Number.isFinite(number) ? number : null;
};

const isLatLngPair = (lat, lng) =>
  lat !== null && lng !== null && Math.abs(lat) <= 90 && Math.abs(lng) <= 180;

const normalizeRoutePoint = (point) => {
  if (Array.isArray(point) && point.length >= 2) {
    const first = toNumber(point[0]);
    const second = toNumber(point[1]);
    if (isLatLngPair(first, second)) return { lat: first, lng: second };
    if (isLatLngPair(second, first)) return { lat: second, lng: first };
  }

  if (point && typeof point === "object") {
    const lat = toNumber(point.lat ?? point.Lat ?? point.latitude ?? point.Latitude);
    const lng = toNumber(point.lng ?? point.Lng ?? point.lon ?? point.Lon ?? point.longitude ?? point.Longitude);
    if (isLatLngPair(lat, lng)) return { lat, lng };
    if (isLatLngPair(lng, lat)) return { lat: lng, lng: lat };
  }

  return null;
};

const normalizeRouteGeometry = (geometry = []) =>
  toArray(geometry).map(normalizeRoutePoint).filter(Boolean);

const normalizeEdgeGeometry = (edge) => {
  const geometryPoints = normalizeRouteGeometry(edge?.geometry);
  if (geometryPoints.length > 1) return geometryPoints;

  const coordinates = edge?.coordinates || edge?.line || edge?.points;
  return normalizeRouteGeometry(coordinates);
};

const normalizeNodeCoordinate = (node) => {
  const lat = toNumber(node?.lat ?? node?.Lat);
  const lng = toNumber(node?.lng ?? node?.Lng);
  return lat !== null && lng !== null ? { lat, lng } : null;
};

const toLatLng = (coordinate) => [coordinate.lat, coordinate.lng];

const createFeatureCollection = (features) => ({
  type: "FeatureCollection",
  features: Array.isArray(features) ? features : [],
});

const getFeatureName = (feature) =>
  feature?.properties?.name
  || feature?.properties?.["name "]
  || feature?.properties?.road_info
  || feature?.properties?.parsed_from_name
  || feature?.id;

const getFeatureLabel = (feature) =>
  feature?.properties?.name || feature?.properties?.["name "] || "";

const getFeatureFunction = (feature) =>
  feature?.properties?.chuc_nang
  || feature?.properties?.function
  || feature?.properties?.description
  || "";

const getFeatureHours = (feature) =>
  feature?.properties?.gio_hoat_dong
  || feature?.properties?.opening_hours
  || "";

const bindTooltip = (layer, label) => {
  if (label) {
    layer.bindTooltip(String(label), { direction: "top", sticky: true });
  }
};

const hasDisplayPolygonName = (feature) => Boolean(getFeatureLabel(feature));

const getCampusPolygonStyle = (feature) => {
  const name = normalizeText(getFeatureLabel(feature));

  if (name.includes("san co")) {
    return { color: "#65A30D", fillColor: "#BBF7D0", fillOpacity: 0.72, weight: 1.6 };
  }

  if (name.includes("bai giu xe") || name.includes("nha giu xe")) {
    return { color: "#64748B", fillColor: "#CBD5E1", fillOpacity: 0.68, weight: 1.5 };
  }

  return { color: "#0369A1", fillColor: "#38BDF8", fillOpacity: 0.58, weight: 1.6 };
};

const formatCoordinate = (coordinate) =>
  coordinate ? `${coordinate.lat.toFixed(6)}, ${coordinate.lng.toFixed(6)}` : "Chưa có tọa độ";

const formatDistance = (value) => {
  const distance = toNumber(value);
  if (distance === null) return "Đang tính";
  return distance >= 1000 ? `${(distance / 1000).toFixed(2)} km` : `${Math.round(distance)} m`;
};

const estimateWalkingTime = (meters) => {
  const distance = toNumber(meters);
  if (distance === null) return "Đang tính";
  return `${Math.max(1, Math.ceil(distance / 80))} phút đi bộ`;
};

const getRouteAlgorithmLabel = (algorithm) =>
  normalizeText(algorithm) === "dijkstra" ? "A*" : (algorithm || "A*");

const hasRestrictedRouteSegments = (route) =>
  Number(route?.restrictedSegments ?? route?.RestrictedSegments ?? 0) > 0;

const toRadians = (value) => (value * Math.PI) / 180;

const calculateSegmentDistance = (startPoint, endPoint) => {
  if (!startPoint || !endPoint) return 0;

  const earthRadius = 6371000;
  const dLat = toRadians(endPoint.lat - startPoint.lat);
  const dLng = toRadians(endPoint.lng - startPoint.lng);
  const lat1 = toRadians(startPoint.lat);
  const lat2 = toRadians(endPoint.lat);
  const a = Math.sin(dLat / 2) ** 2
    + Math.cos(lat1) * Math.cos(lat2) * Math.sin(dLng / 2) ** 2;
  return 2 * earthRadius * Math.asin(Math.sqrt(a));
};

const coordinateValue = (value) => Math.round(value * 1e9) / 1e9;

const orientation = (a, b, c) => {
  const value = ((b.lng - a.lng) * (c.lat - b.lat)) - ((b.lat - a.lat) * (c.lng - b.lng));
  if (Math.abs(value) < 1e-12) return 0;
  return value > 0 ? 1 : 2;
};

const isCoordinateOnSegment = (a, b, c) =>
  coordinateValue(b.lng) <= Math.max(coordinateValue(a.lng), coordinateValue(c.lng))
  && coordinateValue(b.lng) >= Math.min(coordinateValue(a.lng), coordinateValue(c.lng))
  && coordinateValue(b.lat) <= Math.max(coordinateValue(a.lat), coordinateValue(c.lat))
  && coordinateValue(b.lat) >= Math.min(coordinateValue(a.lat), coordinateValue(c.lat));

const areCoordinatesEqual = (left, right) =>
  Math.abs(left.lat - right.lat) < 1e-9 && Math.abs(left.lng - right.lng) < 1e-9;

const isInteriorCoordinateOnSegment = (a, b, c) =>
  isCoordinateOnSegment(a, b, c) && !areCoordinatesEqual(a, b) && !areCoordinatesEqual(c, b);

const isSharedEndpointOnly = (a, b, c, d) => {
  const sharedEndpointCount = [a, b].filter((point) => areCoordinatesEqual(point, c) || areCoordinatesEqual(point, d)).length;
  if (sharedEndpointCount !== 1) return false;

  return !isInteriorCoordinateOnSegment(a, c, b)
    && !isInteriorCoordinateOnSegment(a, d, b)
    && !isInteriorCoordinateOnSegment(c, a, d)
    && !isInteriorCoordinateOnSegment(c, b, d);
};

const doRouteSegmentsIntersect = (a, b, c, d) => {
  const o1 = orientation(a, b, c);
  const o2 = orientation(a, b, d);
  const o3 = orientation(c, d, a);
  const o4 = orientation(c, d, b);

  const intersects = (o1 !== o2 && o3 !== o4)
    || (o1 === 0 && isCoordinateOnSegment(a, c, b))
    || (o2 === 0 && isCoordinateOnSegment(a, d, b))
    || (o3 === 0 && isCoordinateOnSegment(c, a, d))
    || (o4 === 0 && isCoordinateOnSegment(c, b, d));

  return intersects && !isSharedEndpointOnly(a, b, c, d);
};

const calculateBearing = (startPoint, endPoint) => {
  const lat1 = toRadians(startPoint.lat);
  const lat2 = toRadians(endPoint.lat);
  const dLng = toRadians(endPoint.lng - startPoint.lng);
  const y = Math.sin(dLng) * Math.cos(lat2);
  const x = Math.cos(lat1) * Math.sin(lat2)
    - Math.sin(lat1) * Math.cos(lat2) * Math.cos(dLng);
  return (Math.atan2(y, x) * 180) / Math.PI;
};

const normalizeTurnAngle = (angle) => {
  let normalized = angle;
  while (normalized <= -180) normalized += 360;
  while (normalized > 180) normalized -= 360;
  return normalized;
};

const getTurnInstruction = (angle) => {
  const absAngle = Math.abs(angle);
  if (absAngle < 18) return "Tiếp tục đi thẳng";
  if (absAngle < 45) return angle > 0 ? "Chếch phải" : "Chếch trái";
  if (absAngle < 140) return angle > 0 ? "Rẽ phải" : "Rẽ trái";
  return "Quay đầu";
};

const findNearestPlace = (targetCoordinate, routePlaces) => {
  if (!targetCoordinate || !Array.isArray(routePlaces) || routePlaces.length === 0) return null;

  let bestMatch = null;

  for (const place of routePlaces) {
    if (!place?.coordinate) continue;

    const distance = calculateSegmentDistance(targetCoordinate, place.coordinate);
    if (!bestMatch || distance < bestMatch.distance) {
      bestMatch = { place, distance };
    }
  }

  return bestMatch && bestMatch.distance <= 18 ? bestMatch.place : null;
};

const buildNavigationSteps = (coordinates, startPlace, endPlace, routePlaces) => {
  if (!Array.isArray(coordinates) || coordinates.length < 2) return [];

  const steps = [
    {
      title: `Xuất phát tại ${startPlace?.name || "điểm bắt đầu"}`,
      detail: startPlace?.functionText || `Bắt đầu di chuyển từ ${startPlace?.coordinateText || "vị trí đã chọn"}.`,
    },
  ];

  let distanceBuffer = 0;

  for (let index = 1; index < coordinates.length; index += 1) {
    const previous = coordinates[index - 1];
    const current = coordinates[index];
    distanceBuffer += calculateSegmentDistance(previous, current);

    if (index >= coordinates.length - 1) break;

    const next = coordinates[index + 1];
    const currentBearing = calculateBearing(previous, current);
    const nextBearing = calculateBearing(current, next);
    const turnAngle = normalizeTurnAngle(nextBearing - currentBearing);
    const turn = getTurnInstruction(turnAngle);
    const nearestPlace = findNearestPlace(current, routePlaces);

    if (turn === "Tiếp tục đi thẳng") continue;

    const moveHint = distanceBuffer >= 8
      ? `Đi khoảng ${formatDistance(distanceBuffer)}, sau đó`
      : "Di chuyển tiếp rồi";
    const nearbyHint = nearestPlace ? ` gần ${nearestPlace.name}` : "";

    steps.push({
      title: turn,
      detail: `${moveHint} ${turn.toLowerCase()}${nearbyHint}.`,
    });

    distanceBuffer = 0;
  }

  const finalDistance = distanceBuffer || calculateSegmentDistance(
    coordinates[coordinates.length - 2],
    coordinates[coordinates.length - 1],
  );

  steps.push({
    title: `Đến ${endPlace?.name || "điểm đến"}`,
    detail: `${finalDistance >= 4 ? `Đi tiếp khoảng ${formatDistance(finalDistance)}. ` : ""}Bạn đã tới vị trí đích.`,
  });

  return steps;
};

const buildPlaceDetails = (feature, coordinate, fallbackId, node) => {
  const properties = feature?.properties || {};
  const buildingCode = getBuildingCode(node);
  return [
    { label: "Mã nút", value: fallbackId },
    { label: "Tòa", value: properties.building || buildingCode },
    { label: "Tầng", value: properties.floor_label || properties.floor },
    { label: "Mã phòng", value: properties.room_code || properties.room_number },
    { label: "Giờ hoạt động", value: properties.gio_hoat_dong || properties.opening_hours },
    { label: "Chức năng", value: properties.chuc_nang || properties.function || properties.description },
    { label: "Tọa độ", value: formatCoordinate(coordinate) },
  ].filter((item) => item.value !== undefined && item.value !== null && String(item.value).trim() !== "");
};

const buildNodeKeywords = (node) => normalizeText([
  getNodeName(node),
  getNodeId(node),
  buildRoomLabel(node),
  getBuildingCode(node),
].filter(Boolean).join(" "));

const isRoomLikeName = (value) => /^[A-Z]\d?\.\d+/i.test(String(value || "").trim());

const isBlockedRouteBackboneName = (value) => {
  const normalized = normalizeText(value);
  return (normalized.includes("khu") || normalized.includes("nga"))
    && !normalized.includes("hanh lang")
    && !isRoomLikeName(value);
};

const buildCurrentLocationNode = (coordinate, nodeOptions) => {
  if (!coordinate || !Array.isArray(nodeOptions) || nodeOptions.length === 0) return null;

  let nearest = null;
  nodeOptions.forEach((node) => {
    const nodeCoordinate = normalizeNodeCoordinate(node);
    if (!nodeCoordinate) return;
    const distanceMeters = calculateSegmentDistance(coordinate, nodeCoordinate);
    if (!nearest || distanceMeters < nearest.distanceMeters) {
      nearest = { node, distanceMeters };
    }
  });

  return nearest;
};

const MapDirectionHeroSectionConnected = () => {
  const [searchParams] = useSearchParams();
  const [nodes, setNodes] = useState([]);
  const [edges, setEdges] = useState([]);
  const [dataset, setDataset] = useState(null);
  const [start, setStart] = useState("");
  const [end, setEnd] = useState("");
  const [startQuery, setStartQuery] = useState("");
  const [endQuery, setEndQuery] = useState("");
  const [startDropdownOpen, setStartDropdownOpen] = useState(false);
  const [endDropdownOpen, setEndDropdownOpen] = useState(false);
  const [route, setRoute] = useState(null);
  const [status, setStatus] = useState("");
  const [currentLocation, setCurrentLocation] = useState(null);
  const [locationSyncing, setLocationSyncing] = useState(false);
  const mapElementRef = useRef(null);
  const leafletMapRef = useRef(null);
  const mapLayerRef = useRef(null);
  const appliedPrefillKeyRef = useRef("");

  useEffect(() => {
    Promise.all([mapApi.nodes(), mapApi.edges(), mapApi.dataset()])
      .then(([nodeResult, edgeResult, datasetResult]) => {
        const endpointNodes = toArray(nodeResult);
        const datasetNodes = toArray(datasetResult?.nodes);
        const loadedNodes = endpointNodes.length ? endpointNodes : datasetNodes;
        setNodes(loadedNodes);
        setEdges(toArray(edgeResult));
        setDataset(datasetResult);
        notifyInfo(`Đã tải ${loadedNodes.length} điểm bản đồ.`, "Bản đồ đã sẵn sàng");
      })
      .catch((error) => {
        const message = error.message || "Không tải được bản đồ.";
        setStatus(message);
        notifyError(message, "Tải bản đồ thất bại");
      });
  }, []);

  const campusFeatures = useMemo(() => dataset?.layers?.visibleCampus?.features || [], [dataset]);
  const displayCampusFeatures = useMemo(() => campusFeatures.filter(hasDisplayPolygonName), [campusFeatures]);
  const pointFeatures = useMemo(() => dataset?.layers?.hiddenPoints?.features || [], [dataset]);
  const blockedEdges = useMemo(
    () => edges
      .filter((edge) => edge?.restricted)
      .map((edge) => ({ ...edge, normalizedGeometry: normalizeEdgeGeometry(edge) }))
      .filter((edge) => edge.normalizedGeometry.length > 1),
    [edges],
  );

  const featureOptionNodes = useMemo(
    () => pointFeatures
      .map((feature) => {
        const name = getFeatureName(feature);
        const coordinates = feature?.geometry?.coordinates;
        const lng = toNumber(coordinates?.[0]);
        const lat = toNumber(coordinates?.[1]);

        return name && lat !== null && lng !== null
          ? { id: name, name, lat, lng, type: "feature-point", properties: feature?.properties || {} }
          : null;
      })
      .filter(Boolean),
    [pointFeatures],
  );

  const nodeOptions = useMemo(
    () => (nodes.length ? nodes : featureOptionNodes),
    [featureOptionNodes, nodes],
  );

  const nodeById = useMemo(
    () => new Map(nodeOptions.map((node) => [getNodeId(node), node])),
    [nodeOptions],
  );

  const nodeByName = useMemo(
    () => new Map(nodeOptions.flatMap((node) => {
      const entries = [
        normalizeText(getNodeName(node)),
        normalizeText(getNodeId(node)),
        normalizeText(buildRoomLabel(node)),
      ].filter(Boolean);

      return entries.map((key) => [key, node]);
    })),
    [nodeOptions],
  );

  const resolveNode = useCallback((value) => {
    const normalized = normalizeText(value);
    return nodeById.get(value) || nodeByName.get(normalized) || null;
  }, [nodeById, nodeByName]);

  const visibleBlockedEdges = useMemo(
    () => blockedEdges.filter((edge) => {
      const fromNode = resolveNode(edge.fromNodeId ?? edge.from ?? edge.From);
      const toNode = resolveNode(edge.toNodeId ?? edge.to ?? edge.To);
      return isBlockedRouteBackboneName(getNodeName(fromNode))
        && isBlockedRouteBackboneName(getNodeName(toNode));
    }),
    [blockedEdges, resolveNode],
  );

  const routeCoordinates = useMemo(() => {
    const geometryCoordinates = normalizeRouteGeometry(route?.geometry);
    if (geometryCoordinates.length > 1) return geometryCoordinates;

    return (route?.path || [])
      .map((pathNode) => normalizeNodeCoordinate(resolveNode(pathNode)))
      .filter(Boolean);
  }, [resolveNode, route]);

  const getRouteCoordinates = useCallback((routeResult) => {
    const geometryCoordinates = normalizeRouteGeometry(routeResult?.geometry);
    if (geometryCoordinates.length > 1) return geometryCoordinates;

    return (routeResult?.path || [])
      .map((pathNode) => normalizeNodeCoordinate(resolveNode(pathNode)))
      .filter(Boolean);
  }, [resolveNode]);

  const routeCrossesBlockedEdges = useCallback((routeResult) => {
    const points = getRouteCoordinates(routeResult);
    if (points.length < 2 || visibleBlockedEdges.length === 0) return false;

    for (let routeIndex = 1; routeIndex < points.length; routeIndex += 1) {
      const routeStart = points[routeIndex - 1];
      const routeEnd = points[routeIndex];

      for (const blockedEdge of visibleBlockedEdges) {
        const blockedPoints = blockedEdge.normalizedGeometry || [];
        for (let blockedIndex = 1; blockedIndex < blockedPoints.length; blockedIndex += 1) {
          if (doRouteSegmentsIntersect(
            routeStart,
            routeEnd,
            blockedPoints[blockedIndex - 1],
            blockedPoints[blockedIndex],
          )) {
            return true;
          }
        }
      }
    }

    return false;
  }, [getRouteCoordinates, visibleBlockedEdges]);

  const pointFeatureByName = useMemo(() => {
    const entries = pointFeatures
      .map((feature) => [normalizeText(getFeatureName(feature)), feature])
      .filter(([name]) => name);
    return new Map(entries);
  }, [pointFeatures]);

  const getPlaceInfo = useCallback((value) => {
    const node = resolveNode(value);
    const name = getNodeName(node) || value;
    const feature = pointFeatureByName.get(normalizeText(name)) || pointFeatureByName.get(normalizeText(value));
    const coordinate = normalizeNodeCoordinate(node);
    const functionText = getFeatureFunction(feature);
    const hours = getFeatureHours(feature);
    const id = getNodeId(node) || value;

    return {
      id,
      name,
      coordinate,
      coordinateText: formatCoordinate(coordinate),
      functionText,
      hours,
      details: buildPlaceDetails(feature, coordinate, id, node),
    };
  }, [pointFeatureByName, resolveNode]);

  const getSuggestions = useCallback((query) => {
    const normalized = normalizeText(query);
    if (!normalized) return [];

    return nodeOptions
      .filter((node) => buildNodeKeywords(node).includes(normalized))
      .slice(0, 12);
  }, [nodeOptions]);

  const resolveInputNode = useCallback(
    (value, suggestions = []) => resolveNode(value) || suggestions[0] || null,
    [resolveNode],
  );

  const selectStartNode = useCallback((node) => {
    const name = getNodeName(node);
    setStart(getNodeId(node));
    setStartQuery(name);
    setRoute(null);
    setStatus("");
    setStartDropdownOpen(false);
  }, []);

  const selectEndNode = useCallback((node) => {
    const name = getNodeName(node);
    setEnd(getNodeId(node));
    setEndQuery(name);
    setRoute(null);
    setStatus("");
    setEndDropdownOpen(false);
  }, []);

  const startSuggestions = useMemo(() => getSuggestions(startQuery), [getSuggestions, startQuery]);
  const endSuggestions = useMemo(() => getSuggestions(endQuery), [getSuggestions, endQuery]);
  const routePlaces = useMemo(() => (route?.path || []).map(getPlaceInfo), [getPlaceInfo, route?.path]);
  const selectedPlaces = useMemo(() => [getPlaceInfo(start), getPlaceInfo(end)].filter((place) => place.id), [end, getPlaceInfo, start]);
  const startPlace = selectedPlaces[0];
  const endPlace = selectedPlaces[1];
  const navigationSteps = useMemo(
    () => buildNavigationSteps(routeCoordinates, startPlace, endPlace, routePlaces),
    [endPlace, routeCoordinates, routePlaces, startPlace],
  );
  const nearestNodeFromCurrentLocation = useMemo(
    () => buildCurrentLocationNode(currentLocation, nodeOptions),
    [currentLocation, nodeOptions],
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

    if (mapLayerRef.current) {
      mapLayerRef.current.remove();
    }

    const layerGroup = L.layerGroup().addTo(map);
    mapLayerRef.current = layerGroup;

    const campusLayer = L.geoJSON(createFeatureCollection(displayCampusFeatures), {
      style: getCampusPolygonStyle,
      onEachFeature: (feature, layer) => bindTooltip(layer, getFeatureLabel(feature)),
    }).addTo(layerGroup);

    let focusBounds = null;
    if (routeCoordinates.length > 1) {
      const linePoints = routeCoordinates.map(toLatLng);
      const routeBaseLine = L.polyline(linePoints, {
        className: "map-hero__leaflet-route-base",
        color: "#FFFFFF",
        lineCap: "round",
        lineJoin: "round",
        opacity: 0.9,
        weight: 13,
      }).addTo(layerGroup);

      L.polyline(linePoints, {
        className: "map-hero__leaflet-route-line",
        color: "#16A34A",
        lineCap: "round",
        lineJoin: "round",
        opacity: 1,
        weight: 7,
      }).addTo(layerGroup);

      focusBounds = routeBaseLine.getBounds();
    }

    visibleBlockedEdges.forEach((edge) => {
      const linePoints = edge.normalizedGeometry.map(toLatLng);
      if (linePoints.length < 2) return;

      L.polyline(linePoints, {
        color: "#DC2626",
        opacity: 0.95,
        weight: 8,
        dashArray: "10 8",
        lineCap: "butt",
        lineJoin: "round",
      })
        .bindTooltip(
          `${edge.name || "Lối đi bị chặn"}${edge.restrictionReason ? `: ${edge.restrictionReason}` : ""}`,
          { direction: "top", sticky: true },
        )
        .addTo(layerGroup);
    });

    const nodeBounds = L.latLngBounds(nodeOptions.map(normalizeNodeCoordinate).filter(Boolean).map(toLatLng));
    const campusBounds = campusLayer.getBounds();
    const startNode = resolveNode(start);
    const endNode = resolveNode(end);

    [
      { node: startNode, label: "Bắt đầu", color: "#7C3AED" },
      { node: endNode, label: "Đích đến", color: "#A855F7" },
    ].forEach((marker) => {
      const coordinate = normalizeNodeCoordinate(marker.node);
      if (!coordinate) return;

      L.circleMarker(toLatLng(coordinate), {
        color: "#FFFFFF",
        fillColor: marker.color,
        fillOpacity: 1,
        radius: 9,
        weight: 3,
      })
        .bindTooltip(`${marker.label}: ${getNodeName(marker.node)}`, { direction: "top", permanent: false })
        .addTo(layerGroup);
    });

    if (currentLocation) {
      L.circle(toLatLng(currentLocation), {
        radius: 18,
        color: "#2563EB",
        fillColor: "#60A5FA",
        fillOpacity: 0.18,
        weight: 2,
      }).addTo(layerGroup);

      L.circleMarker(toLatLng(currentLocation), {
        color: "#FFFFFF",
        fillColor: "#2563EB",
        fillOpacity: 1,
        radius: 8,
        weight: 3,
      })
        .bindTooltip("Vị trí gần đúng của bạn", { direction: "top" })
        .addTo(layerGroup);
    }

    const nextBounds = focusBounds?.isValid()
      ? focusBounds
      : campusBounds.isValid()
        ? campusBounds
        : nodeBounds.isValid()
          ? nodeBounds
          : null;

    if (nextBounds?.isValid()) {
      map.fitBounds(nextBounds, { padding: [36, 36], maxZoom: routeCoordinates.length > 1 ? 20 : 18 });
    } else {
      map.setView(DEFAULT_CENTER, 18);
    }

    map.invalidateSize();
  }, [currentLocation, displayCampusFeatures, end, nodeOptions, resolveNode, routeCoordinates, start, visibleBlockedEdges]);

  const syncCurrentLocation = () => {
    if (!navigator.geolocation) {
      const message = "Trình duyệt hiện tại không hỗ trợ GPS.";
      setStatus(message);
      notifyWarning(message, "Không hỗ trợ định vị");
      return;
    }

    setLocationSyncing(true);
    navigator.geolocation.getCurrentPosition(
      (position) => {
        const coordinate = {
          lat: position.coords.latitude,
          lng: position.coords.longitude,
        };
        setCurrentLocation(coordinate);
        const nearest = buildCurrentLocationNode(coordinate, nodeOptions);
        if (nearest?.node) {
          selectStartNode(nearest.node);
          notifySuccess(
            `Đã xác định vị trí gần đúng và chọn ${getNodeName(nearest.node)} làm điểm bắt đầu gần nhất.`,
            "Đồng bộ vị trí thành công",
          );
        } else {
          notifyInfo("Đã lấy vị trí hiện tại, nhưng chưa ghép được với node gần nhất.", "Định vị đã bật");
        }
        setLocationSyncing(false);
      },
      (error) => {
        const message = error.message || "Không lấy được vị trí hiện tại.";
        setStatus(message);
        notifyError(message, "Định vị thất bại");
        setLocationSyncing(false);
      },
      {
        enableHighAccuracy: true,
        timeout: 12000,
        maximumAge: 60000,
      },
    );
  };

  const findRoute = async (event) => {
    event.preventDefault();
    setStatus("");
    const fallbackStartNode = nearestNodeFromCurrentLocation?.node || null;
    const startNode = resolveInputNode(startQuery, startSuggestions) || fallbackStartNode;
    const endNode = resolveInputNode(endQuery, endSuggestions);

    if (!startNode || !endNode) {
      setRoute(null);
      const message = "Vui lòng nhập điểm bắt đầu và điểm đến hợp lệ. Bạn cũng có thể dùng GPS để tự động chọn điểm bắt đầu gần nhất.";
      setStatus(message);
      notifyWarning(message, "Chưa chọn đủ điểm");
      return;
    }

    selectStartNode(startNode);
    selectEndNode(endNode);

    try {
      const result = await mapApi.route(getNodeId(startNode), getNodeId(endNode), "dijkstra", false);
      if (!Array.isArray(result?.path) || result.path.length < 2) {
        setRoute(null);
        const message = "Không tìm thấy tuyến kết nối hợp lệ giữa hai điểm đã chọn.";
        setStatus(message);
        notifyWarning(message, "Không tìm được tuyến phù hợp");
        return;
      }

      if (hasRestrictedRouteSegments(result) || routeCrossesBlockedEdges(result)) {
        setRoute(null);
        const message = "Tuyen tim duoc dang di qua khu vuc han che. Vui long chon diem khac hoac mo lai loi di bi chan trong quan tri ban do.";
        setStatus(message);
        notifyWarning(message, "Tuyen di qua loi bi chan");
        return;
      }

      setRoute(result);
      setStatus("");
      notifySuccess(`Đã tìm thấy đường đi với ${result.path.length} điểm trên tuyến.`, "Tìm đường thành công");
    } catch (error) {
      setRoute(null);
      const message = error.message || "Không tìm thấy đường đi.";
      setStatus(message);
      notifyError(message, "Tìm đường thất bại");
    }
  };

  useEffect(() => {
    if (!nodeOptions.length) return;

    const startParam = searchParams.get("start");
    const endParam = searchParams.get("end");
    const prefillKey = `${startParam || ""}|${endParam || ""}`;
    if (!startParam && !endParam) {
      appliedPrefillKeyRef.current = "";
      return;
    }

    if (appliedPrefillKeyRef.current === prefillKey) return;

    const startNode = startParam ? resolveNode(startParam) : null;
    const endNode = endParam ? resolveNode(endParam) : null;

    if (startNode) selectStartNode(startNode);
    if (endNode) selectEndNode(endNode);
    if (endParam && !endNode) {
      setEnd(endParam);
      setEndQuery(endParam);
      setRoute(null);
    }

    appliedPrefillKeyRef.current = prefillKey;

    if (!startNode || !endNode) return;

    const runPrefilledRoute = async () => {
      try {
        const result = await mapApi.route(getNodeId(startNode), getNodeId(endNode), "dijkstra", false);
        if (!Array.isArray(result?.path) || result.path.length < 2) {
          setRoute(null);
          const message = "Không tìm thấy tuyến kết nối hợp lệ giữa hai điểm đã chọn.";
          setStatus(message);
          notifyWarning(message, "Không thể dựng tuyến tự động");
          return;
        }

        if (hasRestrictedRouteSegments(result) || routeCrossesBlockedEdges(result)) {
          setRoute(null);
          const message = "Tuyen tu dong dang di qua khu vuc han che nen da bi chan hien thi.";
          setStatus(message);
          notifyWarning(message, "Tuyen di qua loi bi chan");
          return;
        }

        setRoute(result);
        setStatus("");
        notifyInfo("Đã tự động dựng đường đi theo tham số trên URL.", "Tự động tìm đường");
      } catch (error) {
        setRoute(null);
        const message = error.message || "Không tìm thấy đường đi.";
        setStatus(message);
        notifyError(message, "Không tự động tìm được đường đi");
      }
    };

    runPrefilledRoute();
  }, [nodeOptions, resolveNode, routeCrossesBlockedEdges, searchParams, selectEndNode, selectStartNode]);

  return (
    <section className="map-hero">
      <div className="map-hero__top">
        <div className="map-hero__container">
          <div className="map-hero__grid">
            <div className="map-hero__content">
              <div className="map-hero__eyebrow">Điều hướng khuôn viên · dữ liệu phòng học · gợi ý tuyến đi bộ</div>
              <h1 className="map-hero__title">Bản đồ khuôn viên và tìm đường nhanh</h1>
              <p className="map-hero__description">
                Gõ tên phòng như I1-202, I1-101 hoặc tên địa điểm để nhận gợi ý tức thì. Bạn cũng có thể bật GPS để hệ thống ưu tiên node gần nhất làm điểm bắt đầu.
              </p>

              <div className="map-hero__highlights">
                <span>Tìm phòng học</span>
                <span>Gợi ý theo tên phòng</span>
                <span>Ưu tiên GPS gần nhất</span>
                <span>Hướng dẫn di chuyển mạch lạc</span>
              </div>

              <div className="map-hero__stats">
                <div className="map-hero__stat">
                  <span className="map-hero__stat-label">Điểm nút</span>
                  <span className="map-hero__stat-value">{dataset?.counts?.nodes ?? nodes.length}</span>
                </div>
                <div className="map-hero__stat">
                  <span className="map-hero__stat-label">Tuyến</span>
                  <span className="map-hero__stat-value">{dataset?.counts?.edges ?? 0}</span>
                </div>
                <div className="map-hero__stat">
                  <span className="map-hero__stat-label">Nhập liệu</span>
                  <span className="map-hero__stat-value">Tên phòng / GPS</span>
                </div>
                <div className="map-hero__stat">
                  <span className="map-hero__stat-label">Node gần nhất</span>
                  <span className="map-hero__stat-value">{nearestNodeFromCurrentLocation?.node ? getNodeName(nearestNodeFromCurrentLocation.node) : "Chưa bật GPS"}</span>
                </div>
              </div>
            </div>

            <div className="map-hero__media">
              <div className="map-hero__frame">
                <img
                  src="https://images.unsplash.com/photo-1524661135-423995f22d0b?auto=format&fit=crop&q=80&w=800"
                  alt="Bản đồ khuôn viên TDMU"
                  className="map-hero__image"
                />
              </div>
              <div className="map-hero__floating-tips">
                <div>
                  <span className="map-hero__floating-label">Bước 1</span>
                  <strong>Nhập tên phòng hoặc dùng GPS làm điểm bắt đầu</strong>
                </div>
                <div>
                  <span className="map-hero__floating-label">Bước 2</span>
                  <strong>Nhận hướng dẫn di chuyển ngắn gọn, rõ ràng và dễ theo dõi</strong>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>

      <div className="map-hero__bottom">
        <div className="map-hero__container">
          <div className="map-hero__overlay-card">
            <div className="map-hero__overlay-grid">
              <form className="map-hero__sidebar" onSubmit={findRoute}>
                <div className="map-hero__sidebar-title">Tìm đường đi</div>

                <div className="map-hero__route-card">
                  <div className="map-hero__route-rail" aria-hidden="true">
                    <span className="map-hero__route-dot map-hero__route-dot--start" />
                    <span className="map-hero__route-rail-line" />
                    <span className="map-hero__route-dot map-hero__route-dot--end" />
                  </div>

                  <div className="map-hero__fields">
                    <label className="map-hero__field-label">
                      <span>Điểm bắt đầu</span>
                      <div className="map-hero__field map-hero__field--start">
                        <input
                          placeholder="Nhập tên phòng, tòa nhà hoặc dùng GPS"
                          value={startQuery}
                          onFocus={() => setStartDropdownOpen(Boolean(startQuery.trim()))}
                          onBlur={() => window.setTimeout(() => setStartDropdownOpen(false), 160)}
                          onChange={(event) => {
                            setStartQuery(event.target.value);
                            setStart(event.target.value);
                            setRoute(null);
                            setStartDropdownOpen(Boolean(event.target.value.trim()));
                          }}
                        />
                      </div>
                      <div className="map-hero__field-actions">
                        <button className="map-hero__action-btn" type="button" onClick={syncCurrentLocation} disabled={locationSyncing}>
                          {locationSyncing ? "Đang lấy GPS..." : "Dùng vị trí hiện tại"}
                        </button>
                        {nearestNodeFromCurrentLocation?.node && (
                          <span className="map-hero__field-hint">
                            Gần nhất: {getNodeName(nearestNodeFromCurrentLocation.node)} ({formatDistance(nearestNodeFromCurrentLocation.distanceMeters)})
                          </span>
                        )}
                      </div>
                      {startDropdownOpen && (
                        <div className="map-hero__dropdown">
                          {startSuggestions.length === 0 && <div className="map-hero__dropdown-empty">Nhập thêm ký tự để hệ thống gợi ý phòng phù hợp</div>}
                          {startSuggestions.map((node) => (
                            <button
                              key={getNodeId(node)}
                              type="button"
                              onMouseDown={(event) => event.preventDefault()}
                              onClick={() => selectStartNode(node)}
                            >
                              <span>{getNodeName(node)}</span>
                              <small>{getNodeId(node)}</small>
                            </button>
                          ))}
                        </div>
                      )}
                    </label>

                    <label className="map-hero__field-label">
                      <span>Điểm đến</span>
                      <div className="map-hero__field map-hero__field--end">
                        <input
                          placeholder="Nhập tên phòng hoặc địa điểm cần đến"
                          value={endQuery}
                          onFocus={() => setEndDropdownOpen(Boolean(endQuery.trim()))}
                          onBlur={() => window.setTimeout(() => setEndDropdownOpen(false), 160)}
                          onChange={(event) => {
                            setEndQuery(event.target.value);
                            setEnd(event.target.value);
                            setRoute(null);
                            setEndDropdownOpen(Boolean(event.target.value.trim()));
                          }}
                        />
                      </div>
                      {endDropdownOpen && (
                        <div className="map-hero__dropdown">
                          {endSuggestions.length === 0 && <div className="map-hero__dropdown-empty">Nhập thêm ký tự để hệ thống gợi ý phòng phù hợp</div>}
                          {endSuggestions.map((node) => (
                            <button
                              key={getNodeId(node)}
                              type="button"
                              onMouseDown={(event) => event.preventDefault()}
                              onClick={() => selectEndNode(node)}
                            >
                              <span>{getNodeName(node)}</span>
                              <small>{getNodeId(node)}</small>
                            </button>
                          ))}
                        </div>
                      )}
                    </label>
                  </div>
                </div>

                <button className="map-hero__btn map-hero__btn--primary" type="submit" disabled={!endQuery}>
                  Tìm đường
                </button>

                {status && <p className="map-hero__description">{status}</p>}

                {blockedEdges.length > 0 && (
                  <div className="map-hero__blocked-note">
                    <strong>{blockedEdges.length} lối đi đang bị chặn</strong>
                    <span>Map chỉ vẽ line đỏ trên cạnh đường đi chính bị chặn, các cạnh phụ nối từng phòng vẫn được né khi tìm đường.</span>
                  </div>
                )}

                {route && (
                  <div className="map-hero__trip-overview">
                    <div>
                      <span>Quãng đường</span>
                      <strong>{formatDistance(route.totalCost)}</strong>
                    </div>
                    <div>
                      <span>Thời gian ước tính</span>
                      <strong>{estimateWalkingTime(route.totalCost)}</strong>
                    </div>
                    <div>
                      <span>Thuật toán</span>
                      <strong>{getRouteAlgorithmLabel(route.algorithm)}</strong>
                    </div>
                    <div>
                      <span>GPS</span>
                      <strong>{currentLocation ? "Đã bật" : "Chưa bật"}</strong>
                    </div>
                  </div>
                )}

                <div className="map-hero__place-info">
                  {selectedPlaces.map((place, index) => (
                    <div className="map-hero__info-card" key={`${place.id}-${index}`}>
                      <div className="map-hero__info-kicker">{index === 0 ? "Điểm bắt đầu" : "Điểm đến"}</div>
                      <div className="map-hero__info-title">{place.name}</div>
                      <div className="map-hero__info-grid">
                        {place.details.length ? place.details.map((detail) => (
                          <div key={`${place.id}-${detail.label}`}>
                            <span>{detail.label}</span>
                            <strong>{detail.value}</strong>
                          </div>
                        )) : (
                          <div>
                            <span>Thông tin</span>
                            <strong>Chưa có dữ liệu chi tiết cho địa điểm này</strong>
                          </div>
                        )}
                      </div>
                    </div>
                  ))}
                </div>

                {route && navigationSteps.length > 0 && (
                  <div className="map-hero__steps">
                    <div className="map-hero__route-summary">
                      <div className="map-hero__stat">
                        <span className="map-hero__stat-label">Từ</span>
                        <span className="map-hero__stat-value">{startPlace?.name}</span>
                      </div>
                      <div className="map-hero__stat">
                        <span className="map-hero__stat-label">Đến</span>
                        <span className="map-hero__stat-value">{endPlace?.name}</span>
                      </div>
                    </div>

                    <div className="map-hero__turns">
                      <div className="map-hero__route-title">Hướng dẫn di chuyển</div>
                      <ol className="map-hero__turn-list">
                        {navigationSteps.map((step, index) => (
                          <li className="map-hero__turn-item" key={`${step.title}-${index}`}>
                            <span className="map-hero__turn-index">{index + 1}</span>
                            <div className="map-hero__turn-content">
                              <div className="map-hero__turn-title">{step.title}</div>
                              <div className="map-hero__turn-desc">{step.detail}</div>
                            </div>
                          </li>
                        ))}
                      </ol>
                    </div>
                  </div>
                )}
              </form>

              <div className="map-hero__map">
                <div ref={mapElementRef} className="map-hero__leaflet" aria-label="Bản đồ khuôn viên TDMU" />
                {!dataset && <div className="map-hero__map-empty">Đang tải dữ liệu bản đồ...</div>}
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
};

export default MapDirectionHeroSectionConnected;
