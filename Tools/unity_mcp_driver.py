from __future__ import annotations

import argparse
import asyncio
import json

from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client


SERVER_COMMAND = (
    "/Users/ts/Othre/tokiwa-valley-unity-mcp/.venv/bin/"
    "tokiwa-valley-unity-mcp"
)


async def invoke(tool_name: str, arguments: dict[str, object]) -> None:
    params = StdioServerParameters(command=SERVER_COMMAND, args=[])
    async with stdio_client(params) as (read, write):
        async with ClientSession(read, write) as session:
            await session.initialize()
            result = await session.call_tool(tool_name, arguments)
            payload = {
                "tool": tool_name,
                "is_error": result.isError,
                "structured_content": result.structuredContent,
                "content": [
                    getattr(item, "text", None)
                    for item in result.content
                    if getattr(item, "text", None)
                ],
            }
            print(json.dumps(payload, indent=2, ensure_ascii=False))
            if result.isError:
                raise SystemExit(1)


def main() -> None:
    parser = argparse.ArgumentParser(description="Call the local Unity MCP server.")
    parser.add_argument("tool", help="Unity MCP tool name")
    parser.add_argument("arguments", help="JSON object with tool arguments")
    args = parser.parse_args()
    arguments = json.loads(args.arguments)
    if not isinstance(arguments, dict):
        raise SystemExit("arguments must decode to a JSON object")
    asyncio.run(invoke(args.tool, arguments))


if __name__ == "__main__":
    main()
