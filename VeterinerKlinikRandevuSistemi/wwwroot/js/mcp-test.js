(async () => {
    const el = id => document.getElementById(id);
    const log = el("kayitlar"), panel = el("secim"), status = el("durum");
    const rpc = klinikMcp(log.dataset.url);
    async function call(name, args) {
        const result = await rpc("tools/call", { name, arguments: args });
        const parts = result.content.map(item => {
            try { return JSON.parse(item.text); } catch { return item.text; }
        });
        const data = parts.length === 1 ? parts[0] : parts;
        const card = document.createElement("article");
        card.className = "bg-white border rounded-3 p-3 mb-3";
        const title = document.createElement("h2"), body = document.createElement("pre");
        title.className = "h5";
        title.textContent = "tools/call · " + name;
        body.style.cssText = "white-space:pre-wrap;overflow-wrap:anywhere;margin:0";
        body.textContent = JSON.stringify(args) + "\n\n" + JSON.stringify(data, null, 2);
        card.append(title, body);
        log.prepend(card);
        if (result.isError || data?.basarili === false)
            throw Error(data?.mesaj || "Araç hata döndürdü. Yanıtı kontrol et.");
        status.textContent = "Çağrı tamamlandı.";
        return data;
    }
    function run(id, action) {
        el(id).onclick = async () => {
            panel.disabled = true;
            status.textContent = "İstek gönderiliyor…";
            try { await action(); }
            catch (err) { status.textContent = err.message; }
            finally { panel.disabled = false; }
        };
    }
    function clearSlots() {
        el("saat").replaceChildren();
        el("kaydet").disabled = true;
    }
    el("es").onchange = el("gun").oninput = clearSlots;
    const pet = () => Number(el("hayvan").value);
    const query = () => ({
        hizmetId: Number(el("es").value),
        hekimId: Number(el("es").selectedOptions[0].dataset.hekim),
        tarih: el("gun").value
    });
    run("asi", () => call("asi_takvimi", { hayvanId: pet() }));
    run("ara", async () => {
        clearSlots();
        if (!el("gun").validity.valid) throw Error("Geçerli bir tarih seç.");
        const slots = await call("uygun_saatler", query());
        for (const time of [slots].flat().filter(t => /^\d\d:\d\d$/.test(t)))
            el("saat").add(new Option(time, time));
        if (!el("saat").length) status.textContent = "Boş saat bulunamadı. Başka bir gün seç.";
        else el("kaydet").disabled = !pet();
    });
    run("kaydet", async () => {
        const args = { ...query(), hayvanId: pet(), saat: el("saat").value };
        const detail = [el("hayvan").selectedOptions[0].text, el("es").selectedOptions[0].text,
            args.tarih, args.saat].join(" · ");
        if (!confirm(detail + "\nBu randevu veritabanına kaydedilsin mi?")) {
            status.textContent = "Kayıt yapılmadı.";
            return;
        }
        clearSlots();
        status.textContent = "Kayıt gönderildi. Yanıt gelmezse tekrar denemeden önce üye panelini kontrol et.";
        await call("randevu_olustur", args);
    });
    try {
        const init = await rpc("initialize", { protocolVersion: "2025-06-18", capabilities: {},
            clientInfo: { name: "klinik-web", version: "1.0" } });
        await rpc("notifications/initialized", {}, true);
        const names = (await rpc("tools/list", {})).tools.map(t => t.name);
        el("baglanti").textContent = "MCP " + init.protocolVersion + " · tools/list · " + names.join(" · ");
        if (!["asi_takvimi","uygun_saatler","randevu_olustur"].every(n => names.includes(n)))
            throw Error("Beklenen üç araç listelenemedi.");
        panel.disabled = false;
        el("asi").disabled = !pet();
        el("ara").disabled = !el("es").value;
        if (!pet()) status.textContent = "Aşı takvimi ve kayıt için önce evcil hayvan ekle.";
    } catch (err) {
        el("baglanti").textContent = "Bağlantı kurulamadı. Üye oturumunu kontrol et. " + err.message;
    }
})();
