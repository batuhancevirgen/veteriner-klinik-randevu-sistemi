(() => {
    const dugme = document.querySelector("#pati-ac");
    const etiket = dugme.textContent;
    let panel;

    dugme.onclick = async () => {
        if (panel) {
            panel.showModal();
            return;
        }

        dugme.disabled = true;
        dugme.textContent = "Açılıyor…";
        try {
            const yanit = await fetch(dugme.dataset.url, { cache: "no-store" });
            if (!yanit.ok || yanit.redirected) throw new Error();
            const sablon = document.createElement("template");
            sablon.innerHTML = await yanit.text();
            const pencere = sablon.content.querySelector("dialog#pati");
            if (!pencere) throw new Error();

            hazirla(pencere);
            document.body.append(pencere);
            panel = pencere;
            dugme.textContent = etiket;
            dugme.setAttribute("aria-controls", panel.id);
            panel.showModal();
        } catch {
            dugme.textContent = "Asistan açılamadı · Tekrar dene";
        } finally {
            dugme.disabled = false;
        }
    };

    function hazirla(panel) {
        const hayvan = panel.querySelector("#pati-hayvan");
        const admin = panel.dataset.admin === "true";
        if (!hayvan && !admin) return;
        const secenekler = hayvan?.options ?? [];

        const akis = panel.querySelector("#pati-akis");
        const soru = panel.querySelector("#pati-sor input");
        const arama = panel.querySelector("#pati-ara");
        const hizmet = panel.querySelector("#pati-hizmet");
        const gun = panel.querySelector("#pati-gun");
        const bul = id => panel.querySelector("#pati-" + id);
        const ad = () => hayvan.selectedOptions[0].dataset.ad;
        const pet = () => Number(hayvan.value);
        const sade = t => t.toLocaleLowerCase("tr").replaceAll("ı", "i")
            .normalize("NFD").replace(/\p{M}/gu, "").trim();
        const tarih = iso => new Date(iso + "T12:00:00").toLocaleDateString("tr-TR",
            { day: "numeric", month: "long", year: "numeric" });
        const yarin = new Date(gun.min + "T00:00:00Z");
        yarin.setUTCDate(yarin.getUTCDate() + 1);
        const ertesi = yarin.toISOString().slice(0, 10);
        let rpc, aktif, bekle = false;

        function ekle(tag, metin, sinif, ust) {
            const n = document.createElement(tag);
            n.className = sinif;
            n.textContent = metin;
            ust.append(n);
            return n;
        }
        function yaz(metin, ben = false) {
            const n = ekle("p", metin, ben ? "pati-soru" : "", akis);
            akis.scrollTop = akis.scrollHeight;
            return n;
        }
        function kart(baslik) {
            const k = ekle("div", "", "pati-kart", akis);
            ekle("strong", baslik, "d-block mb-2", k);
            return k;
        }
        function goster(k) {
            akis.scrollTop = k.offsetTop - akis.offsetTop - 10;
        }
        function buton(ust, metin, islem, ana = false) {
            const b = ekle("button", metin, ana ? "pati-chip pati-ana" : "pati-chip", ust);
            b.type = "button";
            b.onclick = () => { if (!bekle && !b.disabled) islem(); };
        }
        function sifirla() {
            aktif = null;
            if (arama) arama.hidden = true;
            akis.querySelectorAll("button").forEach(b => b.disabled = true);
        }
        const gunler = ["Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi"];
        const ekGun = (iso, n) => {
            const d = new Date(iso + "T12:00:00Z");
            d.setUTCDate(d.getUTCDate() + n);
            return d.toISOString().slice(0, 10);
        };
        const hafta = iso => new Date(iso + "T12:00:00Z").getUTCDay();
        const gunNo = q => gunler.findIndex(g => new RegExp("\\b" + sade(g) + "\\b").test(q));
        function gunBul(q) {
            const sayi = q.match(/\b(\d{1,2})[./](\d{1,2})[./](\d{4})\b/);
            if (sayi) return [sayi[3], sayi[2].padStart(2,"0"), sayi[1].padStart(2,"0")].join("-");
            if (/ertesi|sonraki gun|bir gun sonra/.test(q) && plan) return ekGun(plan.gun, 1);
            if (/obur gun|yarindan sonra/.test(q)) return ekGun(gun.min, 2);
            if (/\byarin\b/.test(q)) return ertesi;
            if (/\bbugun\b/.test(q)) return gun.min;
            const i = gunNo(q);
            return i < 0 ? null : ekGun(gun.min, (i + 7 - hafta(gun.min)) % 7);
        }
        const hizmetBul = q => [...hizmet.options].filter(o => o.value && q.includes(sade(o.text)))
            .sort((a,b) => b.text.length - a.text.length)[0];
        let plan = null;
        function dilimBul(q) {
            if (/tum saat|hepsi|butun saat/.test(q)) return "tümü";
            if (/ogleden sonra|ogle sonrasi/.test(q)) return "öğleden sonra";
            if (/sabah|ogleden once/.test(q)) return "sabah";
            return "";
        }
        function uygun(t) {
            if (plan?.dilim === "sabah") return t < "12:00";
            if (plan?.dilim === "öğleden sonra") return t >= "12:00";
            return true;
        }
        function satir(k, baslik, detay) {
            const n = ekle("div", baslik, "pati-satir", k);
            ekle("span", detay, "", n);
        }
        async function klinik(q, mesai, seciliGun = null) {
            const bilgi = await arac("klinik_bilgileri", {});
            if (mesai) {
                const iso = seciliGun || gunBul(q);
                const k = kart("Klinik çalışma saatleri");
                for (const i of iso ? [hafta(iso)] : [1,2,3,4,5,6,0]) {
                    const saat = bilgi.saatler.filter(s => s.gun === i)
                        .map(s => s.acilisSaat.slice(0,5) + " – " + s.kapanisSaat.slice(0,5));
                    satir(k, gunler[i], saat.join(" / ") || "Saat tanımlanmamış");
                }
                return goster(k);
            }
            const es = hizmetBul(q);
            const liste = bilgi.hizmetler.filter(h => !es || h.ad === es.text);
            if (!liste.length) return yaz("Bu hizmet için kayıt bulamadım.");
            const k = kart("Hizmetler ve ücretler");
            for (const h of liste) {
                const fiyat = Number(h.ucret).toLocaleString("tr-TR", {style:"currency", currency:"TRY"});
                satir(k, h.ad, h.muayeneSure + " dk · " + fiyat);
            }
            if (!admin) buton(k, "Randevu al", () => cevapla((es?.text || "") + " için randevu al", "uygun_saatler"));
            goster(k);
        }
        async function profil(gecmis) {
            const h = await arac("hayvan_bilgileri", {hayvanId: pet(), muayeneler: gecmis});
            if (gecmis && !h.kayitlar.length) return yaz(ad() + " için tamamlanmış muayene yok.");
            const k = kart(ad() + (gecmis ? " · Muayene geçmişi" : " · Kayıt bilgileri"));
            if (gecmis) {
                for (const r of h.kayitlar) {
                    ekle("strong", tarih(r.baslangicZamani.slice(0,10)), "d-block border-top pt-2", k);
                    ekle("div", r.muayeneNotu || "Not eklenmemiş.", "mb-2", k);
                }
            } else {
                satir(k, "Tür ve ırk", h.hayvanTur + " · " + h.hayvanIrk);
                satir(k, "Doğum tarihi", tarih(h.hayvanDogumTarih.slice(0,10)));
                satir(k, "Kayıtlı kilo", Number(h.hayvanKg).toLocaleString("tr-TR") + " kg");
            }
            goster(k);
        }
        function yardim() {
            const k = kart("Merhaba, ben Pati!");
            ekle("div", "Bir konu seç veya örneğin “Muayene kaç lira?” diye sor.", "mb-2", k);
            for (const soru of ["Hekimleri listele", "Hizmetler", "Çalışma saatleri", "Hayvan bilgileri",
                "Muayene geçmişi", "Aşı geçmişi", "Sıradaki aşı", "Randevularım", "Randevu al"])
                buton(k, soru, () => cevapla(soru));
            goster(k);
        }
        function yerel(q) {
            if (/^(selam|merhaba|yardim|neler yap|ne yapabili|gunaydin|iyi gunler)/.test(q)) return "yardim";
            if (/ilac|teshis|tedavi oner|kac kilo olmali|ne vermeliyim/.test(q)) return "tibbi_soru";
            if (/mesai|calisma saat|acik mi|kapali mi|kacta (ac|kapan)|kaca kadar/.test(q)) return "calisma_saatleri";
            if (/ucret|fiyat|kac lira|kac tl|ne kadar|hizmetler|kac dakika/.test(q)) return "hizmetler";
            if (/muayene gecmis|muayene not|son muayene|hekim ne yaz|doktor ne yaz/.test(q)) return "muayene_gecmisi";
            if (/hayvan bilg|kilo|agirlig|dogum|irki|cinsi/.test(q)) return "hayvan_bilgileri";
            if (/randevu.*(iptal|degistir|ertele|tasi)/.test(q)) return "yonet";
            if (/randevum|randevular|gidecektim|goturecektim/.test(q)) return "randevularim";
            if (/uygun|musait|bos saat|bos yer|randevu (al|olustur|ist|var)|saat var|getirmek istiyor|randevu talep/.test(q)) return "uygun_saatler";
            if (/hekim|doktor|veteriner|klinikte kim/.test(q)) return "hekimleri_listele";
            if (/\basi|doz/.test(q)) return /gecmis|yapilan|oldu|yapildi|son hangi/.test(q) ? "asi_gecmisi" : "asi_takvimi";
            return "diger";
        }


        function degistir() {
            plan = null;
            sifirla();
            akis.replaceChildren(arama);
            yaz(ad() + " için ne öğrenmek istersin?");
        }
        if (hayvan) hayvan.onchange = degistir;
        panel.onclose = () => {
            if (!bekle && aktif?.onay) {
                sifirla();
                yaz("Onay ekranı kapatıldı. Kayıt yapılmadı.");
            }
        };
        async function calistir(is, kayit = false) {
            if (bekle) return;
            bekle = true;
            const kilit = panel.querySelectorAll("#pati-hayvan, #pati-sor > *, #pati-kisayol button");
            kilit.forEach(n => n.disabled = true);
            const bilgi = yaz(kayit ? "Randevu kaydediliyor…" : "Kontrol ediyorum…");
            try {
                await is();
            } catch {
                rpc = null;
                yaz(kayit ? "Kaydı doğrulayamadım. Tekrar denemeden önce üye panelini kontrol et."
                    : "Bilgileri alamadım. Oturumunu kontrol edip tekrar dene.");
            } finally {
                bilgi.remove();
                kilit.forEach(n => n.disabled = false);
                bekle = false;
            }
        }
        async function arac(name, args) {
            if (!rpc) {
                const istek = klinikMcp(panel.dataset.mcp);
                const init = await istek("initialize", { protocolVersion: "2025-06-18", capabilities: {},
                    clientInfo: { name: "pati-asistan", version: "1.0" } });
                await istek("notifications/initialized", {}, true);
                rpc = istek;
            }
            const sonuc = await rpc("tools/call", { name, arguments: args });
            if (sonuc.isError) throw Error();
            const metinler = sonuc.content.map(c => {
                try { return JSON.parse(c.text); } catch { return c.text; }
            });
            return metinler.length === 1 ? metinler[0] : metinler;
        }
        async function asilar(gecmis) {
            const veri = await arac("asi_takvimi", { hayvanId: pet() });
            const liste = gecmis ? veri.kayitlar : veri.yaklasan;
            if (!liste.length) return yaz(ad() + (gecmis ? " için aşı kaydı yok." : " için yaklaşan doz kaydı yok."));
            const k = kart(ad() + (gecmis ? " · Aşı geçmişi" : " · Yaklaşan aşılar"));
            for (const a of liste) {
                const satir = ekle("div", a.asiAdi, "pati-satir", k);
                ekle("span", tarih(gecmis ? a.asiTarih : a.birdahakiDozTarih), "", satir);
            }
            buton(k, gecmis ? "Sıradaki aşı" : "Aşı geçmişi", () => cevapla(gecmis ? "Sıradaki aşı" : "Aşı geçmişi"));
            goster(k);
        }
        async function hekimler() {
            const veri = await arac("hekimleri_listele", {});
            const liste = [veri].flat();
            if (!liste.length) return yaz("Şu anda kayıtlı hekim yok.");
            const k = kart("Veteriner hekimler · " + liste.length);
            for (const h of liste) {
                const satir = ekle("div", "", "py-2 border-top", k);
                ekle("strong", h.adSoyad, "d-block", satir);
                if (h.uzmanliklar?.length) ekle("div", h.uzmanliklar.join(" · "), "small text-success", satir);
                if (h.hizmetler?.length) ekle("div", h.hizmetler.join(", "), "small text-muted", satir);
            }
            if (!admin) buton(k, "Randevu al", () => cevapla("Randevu al"), true);
            goster(k);
        }
        async function randevular() {
            const res = await fetch(dugme.dataset.url, { cache: "no-store", redirect: "error" });
            if (!res.ok) throw Error();
            const doc = new DOMParser().parseFromString(await res.text(), "text/html");
            const liste = JSON.parse(doc.querySelector("#pati-randevular").textContent).filter(r => r.id === pet());
            yaz(liste.length ? ad() + " için yaklaşan randevular\n" +
                liste.map(r => r.tarih + " · " + r.durum).join("\n") : ad() + " için yaklaşan randevu yok.");
        }
        function form() {
            akis.append(arama);
            if (plan?.dilim && plan.dilim !== "tümü") {
                yaz("Saat filtresi · " + plan.dilim + ". Kaldırmak için “Tüm saatler” yaz.");
                akis.append(arama);
            }
            arama.hidden = false;
            arama.querySelector("button").disabled = false;
            goster(arama);
        }
        async function ara() {
            plan = { hizmet: hizmet.value, gun: gun.value, dilim: plan?.dilim || "tümü" };
            const secim = { hizmetId: Number(hizmet.value), tarih: gun.value };
            const url = new URL(panel.dataset.api, location.origin);
            url.search = new URLSearchParams(secim);
            const res = await fetch(url, { cache: "no-store", redirect: "error" });
            if (!res.ok) throw Error();
            const hekimler = (await res.json()).map(h => ({...h, saatler: h.saatler.filter(uygun)}))
                .filter(h => h.saatler.length);
            if (!hekimler.length) {
                yaz(plan.dilim === "tümü" ? "Bu tarihte uygun saat yok. Başka bir gün seçebilirsin."
                    : "Bu aralıkta yer yok. “Tüm saatler” yazabilir veya başka bir gün seçebilirsin.");
                return form();
            }
            const k = kart(hizmet.selectedOptions[0].text + " · " + tarih(secim.tarih));
            for (const h of hekimler) {
                buton(k, h.hekimAdi + " · " + h.saatler.length + " saat", () => {
                    sifirla();
                    yaz(h.hekimAdi, true);
                    calistir(() => saatler(secim, h));
                });
            }
            if (hekimler.length === 1) {
                k.remove();
                await saatler(secim, hekimler[0]);
            } else goster(k);
        }
        async function saatler(secim, h) {
            const args = { ...secim, hekimId: h.hekimId };
            const veri = await arac("uygun_saatler", args);
            const saat = [veri].flat().filter(t => /^\d\d:\d\d$/.test(t) && uygun(t));
            if (!saat.length) {
                yaz("Bu saatler artık dolu. Yeniden arayalım.");
                return form();
            }
            const hizmetAdi = hizmet.selectedOptions[0].text;
            aktif = { args, saat, hekim: h.hekimAdi, hizmetAdi };
            const k = kart(h.hekimAdi + " · " + hizmetAdi);
            ekle("div", tarih(args.tarih) + " için bir saat seç veya yaz.", "small mb-2", k);
            const grid = ekle("div", "", "pati-grid", k);
            saat.forEach(t => buton(grid, t, () => sec(t)));
            buton(k, "Başka gün veya hekim", () => { sifirla(); form(); });
            goster(k);
        }
        function sec(t) {
            const a = aktif;
            if (!a.saat.includes(t)) return yaz("Bu saat listede yok. Uygun saatlerden birini seç.");
            sifirla();
            yaz(t + " olsun", true);
            const args = { ...a.args, hayvanId: pet(), saat: t };
            plan = null;
            aktif = { onay: true };
            const k = kart("Randevuyu onaylıyor musun?");
            ekle("div", ad() + " · " + a.hizmetAdi, "", k);
            ekle("div", a.hekim + " · " + tarih(args.tarih) + " · " + t, "mb-2", k);
            ekle("small", "Onayladığında talebin hekime iletilecek.", "d-block mb-2", k);
            buton(k, "Onayla", () => {
                sifirla();
                yaz("Onaylıyorum", true);
                calistir(async () => {
                    const r = await arac("randevu_olustur", args);
                    if (r.basarili === false) {
                        yaz(r.mesaj || "Randevu oluşturulamadı.");
                        return form();
                    }
                    if (!r.basarili || !r.randevuId) throw Error();
                    const ok = kart("Talebin kaydedildi · Onay bekliyor");
                    ekle("div", ad() + " · " + tarih(args.tarih) + " · " + t, "mb-2", ok);
                    ekle("a", "Üye panelinde gör", "", ok).href = panel.dataset.panel;
                    goster(ok);
                }, true);
            }, true);
            buton(k, "Vazgeç", vazgec);
            goster(k);
        }
        function vazgec() {
            plan = null;
            sifirla();
            yaz("İşlemi durdurdum. Yeni randevu kaydedilmedi.");
        }
        let sonSorgu = null;
        const sayaclar = {
            program: ["Günlük program", "randevu"],
            bekleyen: ["Onay bekleyen", "gunBekleyen"],
            onaylanan: ["Onaylanmış randevu", "onaylanan"],
            tamamlanan: ["Tamamlanan muayene", "tamamlanan"],
            iptaller: ["İptal edilen", "iptaller"],
            retler: ["Reddedilen", "retler"],
            hekim_sayisi: ["Kayıtlı hekim", "hekim"],
            hayvan_sayisi: ["Kayıtlı hayvan", "hayvan"]
        };
        function yonetimKonusu(q) {
            if (/onayla\b|reddet\b|iptal et\b|randevu.*degistir/.test(q)) return "yonet";
            if (/ozet|genel durum|dagilim|durum nasil/.test(q)) return "ozet";
            if (/kac (tane )?(hekim|veteriner|doktor)|hekim sayi|kadro.*kac/.test(q)) return "hekim_sayisi";
            if (/kac (tane )?(evcil )?hayvan|hayvan sayi|kayitli.*kac hasta|kac hasta.*kayit/.test(q)) return "hayvan_sayisi";
            if (/acik|kapali|acilis|kapanis|kacta ac|mesai|calisma saat/.test(q)) return "calisma_saatleri";
            const durumlar = [
                [/bekle|bekliyor|onaysiz|onaylanmamis|onaylanmadi|sirada/, "bekleyen"],
                [/onayli|onaylan(di|an|mis)|kabul edil|kesinles/, "onaylanan"],
                [/tamamlan|bakildi|bakilan|muayene edil|muayene yap/, "tamamlanan"],
                [/iptal/, "iptaller"], [/redded|ret say|red say/, "retler"]
            ].filter(([desen]) => desen.test(q));
            if (durumlar.length > 1) return "ozet";
            if (durumlar.length) return durumlar[0][1];
            if (/program|yogun|randevu|kac hasta/.test(q)) return "program";
            return yerel(q);
        }
        function yonetimTarihi(q) {
            const iso = q.match(/\b\d{4}-\d{2}-\d{2}\b/);
            if (iso) return iso[0];
            if (/hafta(ya|lik)?\b|\baylik\b|\b(bu|gecen|gelecek) ay\b|arasi|son \d+ gun/.test(q)) return "gecersiz";
            if (/\bdun\b/.test(q)) return ekGun(gun.min, -1);
            if (/\d{1,2}[./]\d{1,2}\b/.test(q) && !/\b\d{1,2}[./]\d{1,2}[./]\d{4}\b/.test(q)) return "gecersiz";
            if (/ertesi gun|sonraki gun/.test(q)) return ekGun(sonSorgu?.gun || gun.min, 1);
            const tek = q.replace(/\b(yarin|bugun|dun)(ki|ku)\b/g, "$1")
                .replace(/\b(pazartesi|sali|carsamba|persembe|cuma|cumartesi|pazar)(ya|ye|na|ne|ki)\b/g, "$1");
            if (/\bdun\b/.test(tek)) return ekGun(gun.min, -1);
            const aylar = "ocak subat mart nisan mayis haziran temmuz agustos eylul ekim kasim aralik".split(" ");
            const ay = aylar.findIndex(a => new RegExp("\\b" + a + "\\b").test(q));
            if (ay !== -1) {
                const m = q.match(/(\d{1,2})\s+[a-z]+(?:\s+(\d{4}))?/);
                return m ? [m[2] || gun.min.slice(0,4), String(ay+1).padStart(2,"0"), m[1].padStart(2,"0")].join("-") : "gecersiz";
            }
            return gunBul(tek);
        }
        async function yonetimOzeti(konu, iso, tum) {
            const url = new URL(panel.dataset.ozet, location.origin);
            url.searchParams.set("tarih", iso);
            const yanit = await fetch(url, { cache: "no-store", redirect: "error" });
            if (!yanit.ok) throw Error();
            const veri = await yanit.json();
            const genel = ["hekim_sayisi", "hayvan_sayisi"].includes(konu);
            const k = kart(genel ? "Klinik kayıtları" : tum ? "Tüm tarihler" : tarih(iso));
            const konular = konu === "ozet" ? ["program", "bekleyen", "onaylanan",
                "tamamlanan", "iptaller", "retler", "hekim_sayisi", "hayvan_sayisi"] : [konu];
            for (const ad of konular) {
                const [baslik, alan] = sayaclar[ad];
                satir(k, baslik, String(veri[tum ? "bekleyen" : alan]));
            }
            if (!genel && !tum) {
                const program = new URL(panel.dataset.panel, location.origin);
                program.searchParams.set("tarih", iso);
                ekle("a", "Günlük programı aç", "d-block mt-2", k).href = program.href;
            }
            if (konu === "bekleyen" || konu === "ozet")
                ekle("a", "Tüm bekleyen talepler", "d-block mt-2", k).href = panel.dataset.bekleyen;
            if (konu === "program" || konu === "ozet")
                ekle("small", "Program sayısına iptal ve retler dahil değildir.", "d-block mt-2", k);
            sonSorgu = genel ? null : { konu, gun: tum ? null : iso };
            goster(k);
        }
        function yoneticiYaniti(q, niyet) {
            const tarihMetni = yonetimTarihi(q);
            const takip = /^(peki |ya |bir de )?(yarin|bugun|dun|ertesi gun|sonraki gun|pazartesi|sali|carsamba|persembe|cuma|cumartesi|pazar)( icin| gunu)?[?.! ]*$/.test(q);
            let konu = niyet || yonetimKonusu(q);
            if (takip) konu = sonSorgu?.konu || "ozet";
            if (konu === "yonet") {
                const k = kart("Sohbetten kayıt değiştirmiyorum.");
                ekle("a", "Randevu yönetimini aç", "", k).href = panel.dataset.bekleyen;
                return goster(k);
            }
            if (konu === "hekimleri_listele") return calistir(hekimler);
            if (konu === "hizmetler") return calistir(() => klinik(q, false));
            if (konu === "yardim") return yaz("Günlük özet, randevu durumları, kayıt sayıları, hekimler, ücretler ve çalışma saatlerini sorabilirsin. Örneğin “Bugün kaç randevu onaylandı?”");
            if (konu === "diger") return yaz("Bu sorguyu desteklemiyorum. Günlük özet veya klinik bilgileri için Yardım yazabilirsin.");
            if (tarihMetni && (!/^\d{4}-\d\d-\d\d$/.test(tarihMetni) ||
                !Number.isFinite(Date.parse(tarihMetni)) || ekGun(tarihMetni, 0) !== tarihMetni))
                return yaz("Tek bir geçerli gün seç. Örneğin 21.12.2026 veya yarın.");
            if (konu === "calisma_saatleri") return calistir(() => klinik(q, true, tarihMetni));
            if (konu !== "ozet" && !Object.hasOwn(sayaclar, konu))
                return yaz("Yönetici olarak günlük özet, hekimler, hizmet ücretleri ve çalışma saatlerini sorabilirsin.");
            const baglam = /^(peki|ya |kaci|bunlar|onlar|ayni gun)/.test(q) ? sonSorgu?.gun : null;
            const herGun = /tum tarihler|butun tarihler|tum zamanlar/.test(q);
            if (herGun && konu !== "bekleyen") return yaz("Bu sayıyı tek bir tarih için verebilirim. Hangi günü seçmek istersin?");
            const tum = konu === "bekleyen" && (herGun || (!tarihMetni && !baglam));
            return calistir(() => yonetimOzeti(konu, tarihMetni || baglam || gun.min, tum));
        }


        async function yorumla(metin) {
            const izin = bul("izin");
            const bilgi = bul("mod");
            if (bekle || !metin.trim()) return;
            const secilenHizmet = hizmetBul(sade(metin));
            const hizmetYaniti = plan && secilenHizmet && sade(metin) === sade(secilenHizmet.text);
            if (!izin?.checked || hizmetYaniti || aktif?.onay || (aktif?.saat && /^(saat )?\d{1,2}[:.]\d{2}/.test(metin)) || (plan && /^(peki |sadece )?(ertesi|sonraki gun|ogleden |sabah|tum saat|vazgec)/.test(sade(metin))) || !panel.dataset.yorum) {
                if (bilgi) bilgi.textContent = "Yerel";
                return cevapla(metin);
            }
            // İsim eşleştirmesi ve kayıt seçimi tarayıcıda kalır.
            const kelimeler = " " + sade(metin).replace(/[^\p{L}\d]+/gu, " ") + " ";
            const aday = [...secenekler].filter(h => kelimeler.includes(" " + sade(h.dataset.ad) + " "));
            if (aday.length > 1) return cevapla(metin);
            if (aday.length && aday[0].value !== hayvan.value) {
                hayvan.value = aday[0].value;
                degistir();
            }
            let soruMetni = sade(metin);
            for (const h of secenekler) {
                const isim = sade(h.dataset.ad);
                if (isim) soruMetni = soruMetni.replaceAll(isim, "evcil hayvan");
            }
            if (/[@<>]|(?:\d[\s()+.-]*){9}|https?:|www\.|parola|sifre|kimlik|adresim|api.key/.test(soruMetni)) {
                bilgi.textContent = "Yerel · Mesaj paylaşılmadı";
                return cevapla(metin);
            }
            sifirla();
            bekle = true;
            const kilit = panel.querySelectorAll("#pati-hayvan, #pati-sor > *, #pati-kisayol button, #pati-izin");
            kilit.forEach(n => n.disabled = true);
            const yukleniyor = yaz("Sorunu yorumluyorum…");
            let sonuc;
            try {
                const yanit = await fetch(panel.dataset.yorum, {
                    method: "POST", credentials: "same-origin", redirect: "error",
                    signal: AbortSignal.timeout(10000),
                    body: new URLSearchParams({
                        metin: soruMetni, yonetim: String(admin),
                        __RequestVerificationToken: panel.querySelector('input[name="__RequestVerificationToken"]').value
                    })
                });
                if (yanit.ok) sonuc = await yanit.json();
            } catch {
                // Ağ hatasında mevcut kurallar devrede kalır.
            } finally {
                kilit.forEach(n => n.disabled = false);
                yukleniyor.remove();
                bekle = false;
            }
            if (!sonuc?.niyet) {
                bilgi.textContent = "Yerel · Model yanıt vermedi";
                return cevapla(metin);
            }
            bilgi.textContent = "Model · " + sonuc.kaynak;
            cevapla(metin, sonuc.niyet);
        }

        function cevapla(metin, niyet) {
            if (bekle || !metin.trim()) return;
            const q = sade(metin);
            if (admin) {
                sifirla();
                yaz(metin, true);
                return yoneticiYaniti(q, niyet);
            }
            const kelime = " " + q.replace(/[^\p{L}\d]+/gu, " ") + " ";
            const aday = [...secenekler].filter(h => kelime.includes(" " + sade(h.dataset.ad) + " "));
            if (aday.length > 1) {
                sifirla();
                return yaz("Yukarıdan tek bir hayvan seçip sorunu tekrar yaz.");
            }
            if (aday.length && aday[0].value !== hayvan.value) {
                hayvan.value = aday[0].value;
                degistir();
            }
            if ((aktif || plan) && /^(vazgec|iptal$|hayir)/.test(q)) return vazgec();
            const zaman = q.match(/^(?:saat )?(\d{1,2})[:.](\d{2})(?: olsun)?[.!]?$/);
            if (aktif?.saat && zaman) return sec(zaman[1].padStart(2, "0") + ":" + zaman[2]);
            if (aktif?.onay && /^(evet|onay|tamam)/.test(q)) return yaz("Kaydetmek için karttaki Onayla düğmesine dokun.");
            const hizmetSec = hizmetBul(q);
            const tarihSec = gunBul(q);
            const dilim = dilimBul(q);
            const devam = plan && !aktif?.onay && (dilim || tarihSec || hizmetSec) &&
                !/ucret|fiyat|kac lira|ne kadar|randevum|iptal|degistir|acik|kapali|gecmis|notu|mesai|calisma|asisi|kilo/.test(q) &&
                (!niyet || ["uygun_saatler","diger"].includes(niyet));
            const onceki = devam ? plan : null;
            sifirla();
            plan = null;
            yaz(metin, true);
            const liste = /hekim|doktor|veteriner/.test(q) && /liste|kimler|hangi|goster|tanit|uzmanlik/.test(q)
                && !/musait|uygun|bos saat|randevu|saat/.test(q);
            if (liste && (!niyet || niyet === "uygun_saatler")) niyet = "hekimleri_listele";
            const islem = devam ? "uygun_saatler" : niyet || yerel(q);
            switch (islem) {
                case "yardim": return yardim();
                case "hekimleri_listele": return calistir(hekimler);
                case "hizmetler": return calistir(() => klinik(q, false));
                case "calisma_saatleri": return calistir(() => klinik(q, true));
                case "hayvan_bilgileri": return calistir(() => profil(false));
                case "muayene_gecmisi": return calistir(() => profil(true));
                case "asi_takvimi": return calistir(() => asilar(false));
                case "asi_gecmisi": return calistir(() => asilar(true));
                case "randevularim": return calistir(randevular);
                case "tibbi_soru": return yaz("Teşhis veya ilaç önerisi veremem. Bir veteriner hekime danışabilirsin.");
                case "yonet": {
                    const k = kart("Randevularını üye panelinden yönetebilirsin.");
                    ekle("a", "Üye paneline git", "", k).href = panel.dataset.panel;
                    return goster(k);
                }
                case "uygun_saatler": {
                    hizmet.value = hizmetSec?.value || onceki?.hizmet || "";
                    gun.value = tarihSec || onceki?.gun || gun.min;
                    plan = { hizmet: hizmet.value, gun: gun.value || gun.min,
                        dilim: dilim || onceki?.dilim || "tümü" };
                    if (!gun.value || !gun.validity.valid) {
                        yaz("Bugün dahil önümüzdeki 14 gün içinde bir gün seç.");
                        return form();
                    }
                    if (hizmet.value && (tarihSec || onceki)) return calistir(ara);
                    yaz(ad() + " için hizmeti ve tarihi seç.");
                    return form();
                }
                default: return yaz("Bunu anlayamadım. Yapabileceklerimi görmek için “Yardım” yazabilirsin.");
            }
        }


        bul("kisayol").onclick = e => { if (e.target.matches("button")) cevapla(e.target.textContent); };
        bul("sor").onsubmit = e => {
            e.preventDefault();
            yorumla(soru.value);
            soru.value = "";
        };
        if (arama) arama.onsubmit = e => {
            e.preventDefault();
            if (bekle) return;
            sifirla();
            yaz(hizmet.selectedOptions[0].text + " · " + tarih(gun.value), true);
            calistir(ara);
        };
    }
})();
