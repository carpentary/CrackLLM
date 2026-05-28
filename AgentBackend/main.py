
# main.py
from fastapi import FastAPI
from fastapi.responses import StreamingResponse
from pydantic import BaseModel
import uvicorn
import json
import asyncio

app = FastAPI()

class ChatRequest(BaseModel):
    agent_type: str
    user_input: str

# 🔹 流式生成器（开发期模拟，后期替换 LangChain）
async def stream_response(agent_type: str, prompt: str):
    yield f"data: {json.dumps({'type': 'text', 'content': '🤖 思考中...'})}\n\n"
    await asyncio.sleep(0.6)
    yield f"data: {json.dumps({'type': 'text', 'content': f'✅ 收到: {prompt}'})}\n\n"
    await asyncio.sleep(0.3)
    
    # 模拟返回操作指令
    action = "import_json" if agent_type == "modeling" else "focus_zone"
    yield f"data: {json.dumps({'type': 'operation', 'data': {'action': action, 'params': {'target': 'Zone-B'}}})}\n\n"
    yield f"data: {json.dumps({'type': 'text', 'content': '✨ 任务完成。'})}\n\n"

@app.post("/api/chat/stream")
async def chat(req: ChatRequest):
    return StreamingResponse(stream_response(req.agent_type, req.user_input), media_type="text/event-stream")

# 🔹 VS 启动入口（支持热重载）
if __name__ == "__main__":
    uvicorn.run("main:app", host="127.0.0.1", port=8000, reload=True, log_level="info")