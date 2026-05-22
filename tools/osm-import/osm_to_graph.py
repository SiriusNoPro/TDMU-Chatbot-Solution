import argparse
import json
import math
import xml.etree.ElementTree as ET


def haversine(lat1, lon1, lat2, lon2):
    r = 6371000.0
    phi1 = math.radians(lat1)
    phi2 = math.radians(lat2)
    dphi = math.radians(lat2 - lat1)
    dlambda = math.radians(lon2 - lon1)
    a = math.sin(dphi / 2) ** 2 + math.cos(phi1) * math.cos(phi2) * math.sin(dlambda / 2) ** 2
    return 2 * r * math.asin(math.sqrt(a))


def parse_osm(osm_path):
    tree = ET.parse(osm_path)
    root = tree.getroot()

    nodes = {}
    for n in root.findall("node"):
        node_id = n.attrib["id"]
        lat = float(n.attrib["lat"])
        lon = float(n.attrib["lon"])
        tags = {t.attrib["k"]: t.attrib["v"] for t in n.findall("tag")}
        nodes[node_id] = {"lat": lat, "lon": lon, "tags": tags}

    ways = []
    for w in root.findall("way"):
        tags = {t.attrib["k"]: t.attrib["v"] for t in w.findall("tag")}
        nds = [nd.attrib["ref"] for nd in w.findall("nd")]
        ways.append({"nodes": nds, "tags": tags})

    return nodes, ways


def build_graph(nodes, ways, highway_filter):
    edges = []
    used_nodes = set()

    for way in ways:
        highway = way["tags"].get("highway", "")
        if highway_filter and highway not in highway_filter:
            continue

        nds = way["nodes"]
        for a, b in zip(nds, nds[1:]):
            if a not in nodes or b not in nodes:
                continue
            na = nodes[a]
            nb = nodes[b]
            cost = haversine(na["lat"], na["lon"], nb["lat"], nb["lon"])
            edges.append({"from": f"N{a}", "to": f"N{b}", "cost": cost})
            used_nodes.add(a)
            used_nodes.add(b)

    map_nodes = []
    for osm_id in used_nodes:
        n = nodes[osm_id]
        tags = n["tags"]
        name = tags.get("ref") or tags.get("name") or f"Node {osm_id}"
        node_type = tags.get("amenity") or tags.get("building") or tags.get("room") or "path"
        map_nodes.append(
            {
                "id": f"N{osm_id}",
                "name": name,
                "type": node_type,
                "lat": n["lat"],
                "lng": n["lon"],
                "weight": 1.0,
            }
        )

    return map_nodes, edges


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--osm", required=True, help="OSM XML export file")
    parser.add_argument("--out", required=True, help="Output folder (map_nodes.json/map_edges.json)")
    parser.add_argument("--highways", default="footway,path,service,residential,steps", help="Comma list of highway=* tags to include")
    args = parser.parse_args()

    highway_filter = {x.strip() for x in args.highways.split(",") if x.strip()}
    nodes, ways = parse_osm(args.osm)
    map_nodes, edges = build_graph(nodes, ways, highway_filter)

    with open(f"{args.out}/map_nodes.json", "w", encoding="utf-8") as f:
        json.dump(map_nodes, f, ensure_ascii=True, indent=2)
    with open(f"{args.out}/map_edges.json", "w", encoding="utf-8") as f:
        json.dump(edges, f, ensure_ascii=True, indent=2)


if __name__ == "__main__":
    main()
