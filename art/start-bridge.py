"""Run in Blender's Text Editor if both Blender connectors share the default port."""
import bpy
import sys

connector = sys.modules.get("mcp_connector_v2")
if connector is None:
    raise RuntimeError("Enable the Antigravity MCP Connector v2 Blender add-on first")
if connector.is_server_running and connector.PORT != 9877:
    raise RuntimeError("Stop the Connector v2 server first, then run this script")
if not connector.is_server_running:
    connector.PORT = 9877
    bpy.ops.mcp.start_server()
print("Blender MCP Connector v2", connector.HOST, connector.PORT)
