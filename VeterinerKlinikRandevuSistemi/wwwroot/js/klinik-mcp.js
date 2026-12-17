function klinikMcp(url) {
    const headers = { "Content-Type": "application/json", Accept: "application/json, text/event-stream" };
    let next = 0;
    async function rpc(method, params, notify = false) {
        const id = notify ? undefined : ++next;
        const res = await fetch(url, {
            method: "POST", headers, credentials: "same-origin", redirect: "error",
            signal: AbortSignal.timeout(20000),
            body: JSON.stringify({ jsonrpc: "2.0", id, method, params })
        });
        if (!res.ok) throw Error("MCP HTTP " + res.status + ". Oturumu kontrol edip sayfayı yenile.");
        const session = res.headers.get("Mcp-Session-Id");
        if (session) headers["Mcp-Session-Id"] = session;
        if (notify) return;
        const raw = await res.text();
        const messages = res.headers.get("content-type")?.includes("text/event-stream")
            ? raw.split(/\r?\n\r?\n/).map(block => block.split(/\r?\n/)
                .filter(line => line.startsWith("data:")).map(line => line.slice(5)).join("\n"))
                .filter(s => s.trim()).map(s => JSON.parse(s))
            : [JSON.parse(raw)];
        const reply = messages.find(m => m.id === id);
        if (reply?.error || !reply?.result) throw Error(reply?.error?.message || "MCP yanıtı alınamadı.");
        if (method === "initialize") headers["MCP-Protocol-Version"] = reply.result.protocolVersion;
        return reply.result;
    }
    return rpc;
}
