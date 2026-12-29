# Tests

[中文](README.md) | [English](README.en.md)

## Star routing

需要 Node.js 22+（`@heroiclabs/nakama-js` 使用全局 WebSocket API，Node.js 20 没有）。
安装依赖并启动一个测试服务器（本地 All-in-One、Linux Server 或远端测试服）：

```bash
cd tests
npm ci --ignore-scripts
NAKAMA_HOST=127.0.0.1 NAKAMA_PORT=7350 NAKAMA_KEY=defaultkey npm run test:routing
```

如果测试服务器使用 HTTPS/WSS，需要额外设置 `NAKAMA_SSL=true`。

测试内容：

- host 发出的 opcode 201 同时到达两个客机；
- guest1 发出的 opcode 202 只到达 host；
- guest2 不收到 guest1 的数据。

预期输出：

```text
STAR_ROUTING_OK
```

## All-in-One 冒烟测试

```powershell
StellarisNakamaAllInOne.exe --server-selftest C:\temp\selftest.txt
```

输出文件应包含 `SMOKE_OK`、`game_port=True`、`db_port=True`。

测试连接地址应通过环境变量配置，不提交真实域名、密钥或服务器地址。
