export const normalizeText = (value) =>
  String(value || "")
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .toLowerCase()
    .trim();

export const getNodeId = (node) => String(node?.id ?? node?.Id ?? "");

export const getNodeProperties = (node) => node?.properties || {};

export const getBuildingCode = (node) => {
  const properties = getNodeProperties(node);
  const explicitBuilding = String(properties.building || "").trim();
  if (explicitBuilding) return explicitBuilding.toUpperCase();

  const id = getNodeId(node);
  const match = id.match(/^([A-Za-z]+\d+)/);
  return match ? match[1].toUpperCase() : "";
};

const getRawRoomCode = (node) => {
  const properties = getNodeProperties(node);
  return String(
    properties.room_code
    || properties.room_number
    || properties.parsed_from_name
    || "",
  ).trim();
};

export const buildRoomLabel = (node) => {
  const buildingCode = getBuildingCode(node);
  const rawRoomCode = getRawRoomCode(node);
  if (buildingCode && rawRoomCode) {
    const sanitizedCode = rawRoomCode
      .replace(new RegExp(`^${buildingCode}[\\s._-]*`, "i"), "")
      .replace(/^[._-]+/, "")
      .trim();
    return `${buildingCode}-${sanitizedCode || rawRoomCode}`;
  }

  return "";
};

export const getNodeName = (node) => {
  const roomLabel = buildRoomLabel(node);
  if (roomLabel) return roomLabel;

  const properties = getNodeProperties(node);
  const preferredName = String(
    node?.name
    ?? node?.Name
    ?? properties.name
    ?? properties["name "]
    ?? properties.parsed_from_name
    ?? "",
  ).trim();

  if (preferredName) {
    return preferredName.replace(".", "-");
  }

  return getNodeId(node);
};

export const buildNodeSearchText = (node) => {
  const properties = getNodeProperties(node);
  const buildingCode = getBuildingCode(node);
  return normalizeText([
    getNodeId(node),
    getNodeName(node),
    buildRoomLabel(node),
    properties.floor_label,
    properties.floor,
    properties.chuc_nang,
    properties.function,
    properties.description,
    properties.room_code,
    properties.room_number,
    properties.parsed_from_name,
    buildingCode,
    buildingCode ? `toa ${buildingCode}` : "",
    buildingCode ? `tòa ${buildingCode}` : "",
    buildingCode ? `block ${buildingCode}` : "",
  ].filter(Boolean).join(" "));
};
