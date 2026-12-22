"""홍보 영상 나레이션을 Gemini로 만든다. 키는 환경 변수로만 받고 저장하지 않는다.

GOOGLE_GEMINI_API_KEY=... python tools/make_voice.py <저장할 폴더> [목소리]
"""
import base64, json, os, sys, urllib.error, urllib.request
from pathlib import Path

out, voice = Path(sys.argv[1]), sys.argv[2] if len(sys.argv) > 2 else "Fenrir"
key = os.environ["GOOGLE_GEMINI_API_KEY"]
out.mkdir(parents=True, exist_ok=True)
fast = "한국 숏폼 광고 나레이션. 친구에게 비밀을 흘리듯 빠르고 능청스럽게, 쉬지 않고 말한다"
lines = {
    1: ("이거 스팀에선 유료인데, 지금은 공짜야.", fast),
    2: ("근데 첫 판은, 아무도 못 깨.", "도발하듯 씩 웃으며 빠르게"),
    3: ("환생할수록 세져서, 나중엔 이렇게 돼!", "점점 신나서 목소리가 커진다. 빠르게"),
    4: ("도시를 다 껐는데, 창문 하나가 안 꺼져. 누구 방일까?", "조용한 밤, 소름 돋은 듯 낮게 속삭인다"),
    5: ("스팀 나오면 유료야. 댓글에 소등, 남기면 링크 보내 줄게!", "다시 밝고 능청스럽게, 짧고 확신 있게"),
}


def find_audio(node):
    """응답 어디에 있든 소리 데이터를 찾는다."""
    if isinstance(node, dict):
        if isinstance(node.get("data"), str) and len(node["data"]) > 2000: return node["data"]
        node = list(node.values())
    if isinstance(node, list):
        for x in node:
            if (r := find_audio(x)): return r


only = {int(x) for x in sys.argv[3:]}   # 번호를 주면 그 줄만 다시 만든다
for n, (text, style) in lines.items():
    if only and n not in only: continue
    body = {"model": "gemini-3.8-flash-tts", "input": [{"type": "user_input", "content": [{"type": "text", "text": text, "annotations": [{"type": "speech_metadata", "style": style}]}]}],
            "response_format": {"type": "audio"}, "generation_config": {"speech_config": [{"voice": voice}]}}
    req = urllib.request.Request("https://generativelanguage.googleapis.com/v1beta/interactions", json.dumps(body).encode(), {"x-goog-api-key": key, "Content-Type": "application/json"})
    try: reply = json.load(urllib.request.urlopen(req, timeout=120))
    except urllib.error.HTTPError as e: sys.exit(f"{n}: HTTP {e.code} {e.read().decode()[:400]}")
    audio = find_audio(reply)
    if not audio: sys.exit(f"{n}: 소리가 없다. {json.dumps(reply)[:400]}")
    (out / f"{n}.wav").write_bytes(base64.b64decode(audio)); print(n, "ok")
