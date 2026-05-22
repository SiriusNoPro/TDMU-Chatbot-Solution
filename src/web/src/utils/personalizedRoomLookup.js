import { getBuildingCode, getNodeId, getNodeName, getNodeProperties, normalizeText } from "./placeLabel";

export const SLOT_DEFINITIONS = [
  { id: "morning", label: "07:00 - 11:30", startTime: "07:00", endTime: "11:30" },
  { id: "afternoon", label: "12:30 - 17:00", startTime: "12:30", endTime: "17:00" },
];

const DAY_LABELS = ["Chủ nhật", "Thứ 2", "Thứ 3", "Thứ 4", "Thứ 5", "Thứ 6", "Thứ 7"];
const PREFERRED_BUILDINGS = ["I1", "I3", "I4", "H1", "E2", "E3", "F2", "F3"];

const COURSE_POOL = [
  { code: "CNTT024", name: "Kỹ thuật lập trình trong phân tích dữ liệu", roomName: "I3-304", lecturerName: "T.T.Thanh" },
  { code: "KTPM034", name: "Kiến trúc và thiết kế phần mềm", roomName: "I3-101", lecturerName: "C.T.Xuan" },
  { code: "LING005", name: "An toàn và bảo mật thông tin", roomName: "E3-101", lecturerName: "N.T.Phuong" },
  { code: "LING210", name: "Quản lý dự án công nghệ thông tin", roomName: "E2-102", lecturerName: "C.T.Xuan" },
  { code: "LING358", name: "Trí tuệ nhân tạo", roomName: "I1-203", lecturerName: "B.S.Vuong" },
  { code: "CNTT044", name: "Đồ án cơ sở ngành", roomName: "I4-109", lecturerName: "N.T.Vu" },
  { code: "KTPM031", name: "Phân tích, thiết kế hướng đối tượng", roomName: "I4-211", lecturerName: "N.T.Thuy" },
  { code: "LING109", name: "Lập trình Web", roomName: "I4-212", lecturerName: "V.Q.Luong" },
];

const FIXED_ACCOUNT_PROFILES = {
  "2324802010017@student.tdmu.edu.vn": {
    displayName: "Sinh viên Google 2324802010017",
    plan: [
      { dayOffset: 0, slotId: "morning", courseCode: "CNTT024" },
      { dayOffset: 0, slotId: "afternoon", courseCode: "LING358" },
      { dayOffset: 1, slotId: "morning", courseCode: "KTPM034" },
      { dayOffset: 1, slotId: "afternoon", courseCode: "LING005" },
    ],
  },
  "it.tester.student@student.tdmu.edu.vn": {
    displayName: "Sinh viên test CNTT",
    plan: [
      { dayOffset: 0, slotId: "morning", courseCode: "LING210" },
      { dayOffset: 0, slotId: "afternoon", courseCode: "CNTT044" },
      { dayOffset: 1, slotId: "morning", courseCode: "KTPM031" },
      { dayOffset: 1, slotId: "afternoon", courseCode: "LING109" },
    ],
  },
};

const formatDateKey = (date) => {
  const year = date.getFullYear();
  const month = `${date.getMonth() + 1}`.padStart(2, "0");
  const day = `${date.getDate()}`.padStart(2, "0");
  return `${year}-${month}-${day}`;
};

const addDays = (date, amount) => {
  const next = new Date(date);
  next.setDate(next.getDate() + amount);
  return next;
};

const hashString = (value) => {
  const text = String(value || "tdmu-room-lookup");
  let hash = 0;
  for (let index = 0; index < text.length; index += 1) {
    hash = ((hash << 5) - hash + text.charCodeAt(index)) | 0;
  }
  return Math.abs(hash);
};

const getFunctionText = (node) => {
  const properties = getNodeProperties(node);
  return String(properties.chuc_nang || properties.function || properties.description || "").trim();
};

const getCoordinate = (node) => {
  const lat = Number(node?.lat ?? node?.Lat);
  const lng = Number(node?.lng ?? node?.Lng);
  return Number.isFinite(lat) && Number.isFinite(lng) ? { lat, lng } : null;
};

const isTeachingRoom = (node) => {
  const functionText = normalizeText(getFunctionText(node));
  if (!functionText) return false;

  return functionText.includes("phuc vu hoc tap")
    || functionText.includes("phục vụ học tập")
    || functionText.includes("giang day")
    || functionText.includes("giảng dạy")
    || functionText.includes("phong hoc")
    || functionText.includes("phòng học")
    || functionText.includes("hoc cac mon tin hoc")
    || functionText.includes("học các môn tin học");
};

const comparePreferredRoom = (left, right) => {
  const leftBuilding = getBuildingCode(left);
  const rightBuilding = getBuildingCode(right);
  const leftPriority = PREFERRED_BUILDINGS.indexOf(leftBuilding);
  const rightPriority = PREFERRED_BUILDINGS.indexOf(rightBuilding);
  const safeLeftPriority = leftPriority === -1 ? Number.MAX_SAFE_INTEGER : leftPriority;
  const safeRightPriority = rightPriority === -1 ? Number.MAX_SAFE_INTEGER : rightPriority;
  if (safeLeftPriority !== safeRightPriority) return safeLeftPriority - safeRightPriority;
  return getNodeName(left).localeCompare(getNodeName(right));
};

const dedupeById = (items) => {
  const seen = new Map();
  items.forEach((item) => {
    const id = getNodeId(item);
    if (id && !seen.has(id)) {
      seen.set(id, item);
    }
  });
  return Array.from(seen.values());
};

export const getEligibleTeachingRooms = (nodes) => {
  const safeNodes = Array.isArray(nodes) ? nodes : [];
  const preferredTeachingRooms = safeNodes
    .filter((node) => isTeachingRoom(node) && PREFERRED_BUILDINGS.includes(getBuildingCode(node)))
    .sort(comparePreferredRoom);

  const fallbackTeachingRooms = safeNodes
    .filter((node) => isTeachingRoom(node) && !PREFERRED_BUILDINGS.includes(getBuildingCode(node)))
    .sort(comparePreferredRoom);

  const fallbackPreferredRooms = safeNodes
    .filter((node) => PREFERRED_BUILDINGS.includes(getBuildingCode(node)))
    .sort(comparePreferredRoom);

  return dedupeById([
    ...preferredTeachingRooms,
    ...fallbackTeachingRooms,
    ...fallbackPreferredRooms,
  ]).filter((node) => getCoordinate(node));
};

export const buildPersonalizedRoomPlan = (user, eligibleRooms, options = {}) => {
  const roomPool = Array.isArray(eligibleRooms) ? eligibleRooms : [];
  if (!roomPool.length) {
    return { days: [], rooms: [] };
  }

  const userSeed = [
    user?.id,
    user?.username,
    user?.email,
    user?.displayName,
  ].filter(Boolean).join("|");
  const hash = hashString(userSeed);
  const fixedProfile = FIXED_ACCOUNT_PROFILES[String(user?.email || "").trim().toLowerCase()] || null;
  const today = options.baseDate ? new Date(options.baseDate) : new Date();
  const dayCount = Math.max(2, Number(options.dayCount) || 5);
  const days = [];
  const usedRoomIds = new Set();
  const courseByCode = new Map(COURSE_POOL.map((course) => [course.code, course]));
  const roomByName = new Map(roomPool.map((room) => [normalizeText(getNodeName(room)), room]));

  if (fixedProfile?.plan?.length) {
    for (let dayIndex = 0; dayIndex < dayCount; dayIndex += 1) {
      const date = addDays(today, dayIndex);
      const entries = fixedProfile.plan
        .filter((item) => item.dayOffset === dayIndex)
        .map((item) => {
          const slot = SLOT_DEFINITIONS.find((candidate) => candidate.id === item.slotId);
          const course = courseByCode.get(item.courseCode);
          const room = roomByName.get(normalizeText(course?.roomName));
          const coordinate = getCoordinate(room);
          const roomId = getNodeId(room);

          if (!slot || !course || !room || !coordinate || !roomId) {
            return null;
          }

          usedRoomIds.add(roomId);
          return {
            id: `${formatDateKey(date)}-${slot.id}-${roomId}`,
            slotId: slot.id,
            slotLabel: slot.label,
            startTime: slot.startTime,
            endTime: slot.endTime,
            courseCode: course.code,
            courseName: course.name,
            lecturerName: course.lecturerName,
            roomId,
            roomName: getNodeName(room),
            buildingCode: getBuildingCode(room),
            functionText: getFunctionText(room),
            coordinate,
          };
        })
        .filter(Boolean);

      days.push({
        id: formatDateKey(date),
        date,
        dayLabel: DAY_LABELS[date.getDay()],
        fullLabel: `${DAY_LABELS[date.getDay()]} ${date.getDate()}/${date.getMonth() + 1}`,
        entries,
        activeRoomIds: entries.map((entry) => entry.roomId),
      });
    }

    const rooms = roomPool.filter((room) => usedRoomIds.has(getNodeId(room)));
    return {
      days,
      rooms,
      profileName: fixedProfile.displayName || null,
    };
  }

  for (let dayIndex = 0; dayIndex < dayCount; dayIndex += 1) {
    const date = addDays(today, dayIndex);
    const roomCount = ((hash + dayIndex) % 4 === 0) ? 1 : 2;
    const entries = [];

    for (let slotIndex = 0; slotIndex < roomCount; slotIndex += 1) {
      const slot = SLOT_DEFINITIONS[slotIndex];
      const roomIndexBase = fixedProfile
        ? fixedProfile.roomOffset + dayIndex * 2 + slotIndex
        : hash + dayIndex * 3 + slotIndex * 5;
      const room = roomPool[roomIndexBase % roomPool.length];
      const courseIndex = (hash + dayIndex * 2 + slotIndex) % COURSE_POOL.length;
      const course = COURSE_POOL[courseIndex];
      const coordinate = getCoordinate(room);
      const roomId = getNodeId(room);
      usedRoomIds.add(roomId);

      entries.push({
        id: `${formatDateKey(date)}-${slot.id}-${roomId}`,
        slotId: slot.id,
        slotLabel: slot.label,
        startTime: slot.startTime,
        endTime: slot.endTime,
        courseCode: course.code,
        courseName: course.name,
        lecturerName: course.lecturerName,
        roomId,
        roomName: getNodeName(room),
        buildingCode: getBuildingCode(room),
        functionText: getFunctionText(room),
        coordinate,
      });
    }

    days.push({
      id: formatDateKey(date),
      date,
      dayLabel: DAY_LABELS[date.getDay()],
      fullLabel: `${DAY_LABELS[date.getDay()]} ${date.getDate()}/${date.getMonth() + 1}`,
      entries,
      activeRoomIds: entries.map((entry) => entry.roomId),
    });
  }

  const rooms = roomPool.filter((room) => usedRoomIds.has(getNodeId(room)));
  return {
    days,
    rooms,
    profileName: fixedProfile?.displayName || null,
  };
};

export const buildLookupMapRooms = (eligibleRooms, personalizedRooms) => {
  const preferred = (Array.isArray(eligibleRooms) ? eligibleRooms : []).slice(0, 32);
  return dedupeById([...(personalizedRooms || []), ...preferred]);
};

export const filterRoomsByQuery = (rooms, query) => {
  const needle = normalizeText(query);
  if (!needle) return rooms;

  return (rooms || []).filter((room) => normalizeText([
    getNodeName(room),
    getNodeId(room),
    getBuildingCode(room),
    getFunctionText(room),
  ].filter(Boolean).join(" ")).includes(needle));
};
