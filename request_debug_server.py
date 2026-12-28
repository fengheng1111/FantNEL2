# -*- coding: utf-8 -*-
"""
请求调试服务：
- 监听任意 HTTP 方法（GET/POST/PUT/PATCH/DELETE/OPTIONS...）
- 将请求方法、完整 URL、请求头、查询参数、请求体、来源 IP 打印到控制台
- 返回 JSON 回显，并带上 CORS 头，方便前端页面直接调用

用法：
    python request_debug_server.py                  # 默认 0.0.0.0:8000
    python request_debug_server.py --port 9000
    python request_debug_server.py --host 127.0.0.1 --port 8000
"""

import argparse
import json
import sys
import time
from datetime import datetime
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import parse_qs, urlsplit

LINE = "=" * 78
SUB = "-" * 78


def pretty_body(raw: bytes) -> str:
    """尽量以人类可读的形式展示请求体。"""
    if not raw:
        return "(empty)"
    text = None
    for enc in ("utf-8-sig", "gbk"):
        try:
            text = raw.decode(enc)
            break
        except UnicodeDecodeError:
            continue
    if text is None:
        return "(binary, %d bytes) %s" % (len(raw), raw[:64].hex())

    stripped = text.strip()
    if stripped and stripped[0] in "{[":
        try:
            return json.dumps(json.loads(stripped), ensure_ascii=False, indent=2)
        except ValueError:
            pass
    return text


class DebugHandler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"
    server_version = "RequestDebug/1.0"
    sys_version = ""

    # 让所有 do_XXX 方法（包括自定义方法）都走同一个处理函数
    def __getattr__(self, name):
        if name.startswith("do_"):
            return self.handle_any
        raise AttributeError(name)

    def _read_body(self) -> bytes:
        if "chunked" in (self.headers.get("Transfer-Encoding") or "").lower():
            chunks = []
            while True:
                line = self.rfile.readline(65536).strip()
                if not line:
                    break
                try:
                    size = int(line.split(b";")[0], 16)
                except ValueError:
                    break
                if size == 0:
                    while self.rfile.readline(65536) not in (b"\r\n", b"\n", b""):
                        pass
                    break
                chunks.append(self.rfile.read(size))
                self.rfile.read(2)  # 每个分块末尾的 CRLF
            return b"".join(chunks)

        try:
            length = int(self.headers.get("Content-Length") or 0)
        except ValueError:
            length = 0
        return self.rfile.read(length) if length > 0 else b""

    def handle_any(self):
        body = self._read_body()
        client_ip, client_port = self.client_address[:2]
        host = self.headers.get("Host", "%s:%d" % self.server.server_address[:2])
        full_url = "http://%s%s" % (host, self.path)
        query = parse_qs(urlsplit(self.path).query, keep_blank_values=True)

        out = [
            LINE,
            "[%s] %s %s  (%s)" % (
                datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
                self.command,
                self.path,
                self.request_version,
            ),
            "Full URL : %s" % full_url,
            "Client   : %s:%d" % (client_ip, client_port),
        ]
        if query:
            out.append("Query    : %s" % json.dumps(query, ensure_ascii=False))
        out.append("Headers  :")
        for key, value in self.headers.items():
            out.append("  %s: %s" % (key, value))
        out.append("Body     :")
        for line in pretty_body(body).splitlines() or [""]:
            out.append("  " + line)
        out.append(SUB)
        print("\n".join(out), flush=True)

        # 回显
        try:
            body_text = body.decode("utf-8")
        except UnicodeDecodeError:
            body_text = body.hex()

        payload = json.dumps({
            "ok": True,
            "time": datetime.now().isoformat(timespec="seconds"),
            "method": self.command,
            "url": full_url,
            "path": urlsplit(self.path).path,
            "query": query,
            "headers": dict(self.headers.items()),
            "body": body_text,
            "client": "%s:%d" % (client_ip, client_port),
        }, ensure_ascii=False, indent=2).encode("utf-8")

        self.send_response(200)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(payload)))
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("Access-Control-Allow-Methods", "*")
        self.send_header(
            "Access-Control-Allow-Headers",
            self.headers.get("Access-Control-Request-Headers", "*"),
        )
        self.end_headers()
        if self.command != "HEAD":
            self.wfile.write(payload)

    def log_message(self, fmt, *args):
        # 关闭默认的访问日志，避免与自定义输出重复
        pass


def main():
    parser = argparse.ArgumentParser(description="打印收到的 HTTP 请求信息的调试服务")
    parser.add_argument("--host", default="0.0.0.0", help="监听地址，默认 0.0.0.0")
    parser.add_argument("--port", type=int, default=8000, help="监听端口，默认 8000")
    args = parser.parse_args()

    try:
        sys.stdout.reconfigure(encoding="utf-8")
    except Exception:
        pass

    httpd = ThreadingHTTPServer((args.host, args.port), DebugHandler)
    display_host = "127.0.0.1" if args.host == "0.0.0.0" else args.host
    print(LINE)
    print("Request debug server started")
    print("  Listening : http://%s:%d" % (display_host, args.port))
    print("  Any path / any method is accepted. Press Ctrl+C to stop.")
    print(LINE, flush=True)
    try:
        httpd.serve_forever()
    except KeyboardInterrupt:
        print("\nStopped.")
    finally:
        httpd.server_close()


if __name__ == "__main__":
    main()
