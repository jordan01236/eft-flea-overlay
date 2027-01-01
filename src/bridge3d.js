// ---------- added by the overlay: the bar on the left, its panels, your position, quests and routes ----------
{
  const host = window.chrome?.webview, send = (cmd, more) => host?.postMessage({ cmd, ...more });
  const el = (tag, cls, ...kids) => { const e = document.createElement(tag); if (cls) e.className = cls; for (const k of kids) if (k != null && k !== false && k !== '') e.append(k); return e; };
  const btn = (text, cls, click, tip) => { const b = el('button', cls, text); b.onclick = e => { e.stopPropagation(); click(e); }; if (tip) b.title = tip; return b; };
  const keep = { get: (k, d) => { try { return localStorage.getItem(k) ?? d; } catch (e) { return d; } }, set: (k, v) => { try { localStorage.setItem(k, v); } catch (e) { } } };
  const up = location.pathname.split('/').length > 3 ? '../../' : '../';
  document.head.appendChild(el('style', '', `
:root{--w:78px;--p:336px;--y:#ffd43b;--g:#4fd1a1;--c1:#15171b;--c2:#1c1f24;--c3:#262a31;--c4:#343942;--d:#9aa2ad}
#title,#pToggle,#info,#layers,#tools{display:none!important}
#ovBar,#ovPane,#ovWide,#ovPills,#ovGo,#ovNote,#ovKey,#ovHello{font:500 14px/1.35 Bahnschrift,'Segoe UI',sans-serif;color:#eef0f3;box-sizing:border-box}
#ovBar *,#ovPane *,#ovWide *,#ovPills *,#ovGo *,#ovHello *{box-sizing:border-box}
#ovBar{position:fixed;left:0;top:0;bottom:0;width:var(--w);z-index:40;background:var(--c1);border-right:1px solid #2a2e35;display:flex;flex-direction:column;overflow:hidden auto;scrollbar-width:none}
#ovBar .logo{text-align:center;padding:10px 0 6px;font-size:12.5px;color:#c8cdd4}#ovBar .logo b{display:block;width:40px;margin:0 auto 5px;background:#e8230f;color:#fff;font-size:17px;line-height:28px}
#ovBar .logo i,.seg button i{display:inline-block;width:6px;height:6px;border-radius:50%;background:var(--g);margin-right:4px;vertical-align:middle}
#ovBar button{all:unset;box-sizing:border-box;width:100%;padding:9px 0 8px;text-align:center;cursor:pointer;color:#e3e6ea;font:600 13px/1.1 Bahnschrift,'Segoe UI',sans-serif;position:relative;flex:none}
#ovBar button svg{display:block;margin:0 auto 5px;width:24px;height:24px;fill:none;stroke:currentColor;stroke-width:1.9;stroke-linecap:round;stroke-linejoin:round}
#ovBar button:hover{background:#1d2025}#ovBar button.on{color:var(--y);background:#1f2228}
#ovBar button em{position:absolute;left:50%;margin-left:6px;top:4px;min-width:19px;height:19px;padding:0 4px;border-radius:10px;background:var(--y);color:#111;font:700 12px/19px Bahnschrift,'Segoe UI',sans-serif}#ovBar .gap{flex:1;min-height:6px}
#ovPane{position:fixed;left:var(--w);top:0;bottom:0;width:var(--p);z-index:39;background:var(--c2);border-right:1px solid #2a2e35;display:none;flex-direction:column}
#ovPane.show{display:flex}#ovPane .top{display:flex;justify-content:space-between;align-items:center;padding:16px 18px 10px}#ovPane .top h2,#ovWide h2{margin:0;font-size:21px;font-weight:700;color:#fff}
#ovPane .grip{position:absolute;right:-4px;top:0;bottom:0;width:9px;cursor:ew-resize;touch-action:none;z-index:2}#ovPane .grip:hover,#ovPane .grip:active{background:linear-gradient(90deg,transparent 3px,var(--y) 3px 6px,transparent 6px)}
body.ovPop{margin:0;background:var(--c2);overflow:hidden}body.ovPop #ovPane{left:0;width:100%;border:0}
.x{all:unset;cursor:pointer;font-size:20px;line-height:1;padding:4px 8px;color:#fff}.x:hover{color:var(--y)}
#ovPane .body{flex:1;overflow:hidden auto;padding:0 18px 16px;scrollbar-color:#59606b transparent;scrollbar-width:thin}#ovPane .foot{display:flex;gap:8px;padding:12px 18px;border-top:1px solid #2a2e35}#ovPane .foot:empty{display:none}#ovPane .foot button{flex:1}
#ovPane section{display:none}#ovPane section.show{display:block}#ovPane h3,#ovWide h3{margin:18px 0 8px;font-size:14.5px;font-weight:700;color:#fff}
.dim{color:var(--d);font-size:13px}.gold{color:var(--y)}.warn{color:#ffb454;font-size:13px}.green{color:var(--g)}
.b{all:unset;box-sizing:border-box;cursor:pointer;background:var(--c4);color:#fff;border-radius:5px;padding:8px 13px;font:600 13.5px/1.2 Bahnschrift,'Segoe UI',sans-serif;text-align:center}.b:hover{background:#434954}.b.y{background:var(--y);color:#111}.b.y:hover{background:#ffe06b}.b.s{padding:6px 10px;font-size:13px}.b[disabled]{opacity:.45;cursor:default}.b.bad{background:#7a2620}
.duo{display:flex;gap:8px;margin:8px 0}.duo .b{flex:1}
.seg{display:flex;background:#111317;border-radius:6px;padding:3px;margin-bottom:10px}.seg button{all:unset;box-sizing:border-box;flex:1;text-align:center;cursor:pointer;padding:9px 4px;border-radius:5px;font:600 13.5px/1 Bahnschrift,'Segoe UI',sans-serif;color:#eef0f3;white-space:nowrap}.seg button:hover{color:var(--y)}.seg button.on{background:var(--y);color:#111}.seg.grey button.on{background:#59606b;color:#fff}.seg button.on i{background:#0a7d4f}
.in{width:100%;font:600 14px Bahnschrift,'Segoe UI',sans-serif;color:#fff;background:#111317;border:1px solid #343942;border-radius:5px;padding:10px 12px;outline:none}.in:focus{border-color:#6b7380}select.in{padding:9px 8px}
.map{display:flex;align-items:center;gap:12px;padding:4px;margin-top:6px;border:2px solid transparent;background:var(--c3);border-radius:6px;cursor:pointer;font-weight:700;font-size:15px}.map:hover{background:#2f343c}.map.on{border-color:#e8230f}.map img,.map i{width:66px;height:38px;object-fit:cover;border-radius:3px;background:#111317;flex:none}.map span{flex:1}.map b{color:var(--y);padding-right:12px;font-size:16px}.map small{color:var(--d);font-weight:500;padding-right:12px}
.q{padding:9px 8px;margin:0 -8px 3px;border-radius:6px;cursor:pointer;border:2px solid transparent}.q:hover{background:#23272d}.q.open{background:var(--c3)}.q.pick{border-color:var(--g)}
.q .h{display:flex;gap:12px}.no{flex:none;width:26px;height:26px;border-radius:4px;background:var(--y);color:#111;font:700 14px/26px Bahnschrift,'Segoe UI',sans-serif;text-align:center}.no.any{background:#4a505a}.no.red{background:#e8230f;color:#fff}.no.st{background:#fff}.way{background:var(--c3);border-left:4px solid var(--y);border-radius:5px;padding:10px 12px;margin:8px 0}.way b{color:#fff}.way .duo{margin:8px 0 0}.stp{display:inline-block;background:#fff;color:#111;border-radius:4px;padding:0 6px;margin-right:7px;font-weight:700;font-size:12px}
.q .nm{font-weight:700;font-size:15px;color:#fff}.q .s1{overflow:hidden;display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical}.q.open .s1,.q .st{display:none}.q.open .st{display:block;margin-top:9px}.q .away{color:var(--y);font-weight:700;font-size:13px}
.step{display:flex;gap:9px;padding:9px 0;border-top:1px solid #3a3f48;align-items:flex-start}.step .tx{flex:1}.step.ok .tx{opacity:.45;text-decoration:line-through}.step .nd{display:block;color:var(--y);font-size:12.5px}
.ck{all:unset;box-sizing:border-box;flex:none;cursor:pointer;width:20px;height:20px;border:2px solid #6b7380;border-radius:3px;background:#3a3f48;font:700 14px/16px 'Segoe UI';text-align:center;color:transparent}.ck.on{background:var(--g);border-color:var(--g);color:#0c1a14}.ck.big{width:42px;height:42px;font-size:20px;line-height:38px;border-radius:6px;background:transparent;color:#6b7380}.ck.big.on{background:var(--g);color:#0c1a14}
.row{display:flex;align-items:center;gap:10px}.row>.f{flex:1;min-width:0}
.exit{background:var(--c3);border-radius:5px;padding:9px 11px;margin-top:5px;cursor:pointer;display:flex;gap:8px;align-items:center;border:2px solid transparent}.exit:hover{background:#2f343c}.exit.on{border-color:var(--g)}.exit .f{flex:1;font-weight:700}.exit .f small{display:block;font-weight:500;color:#d9c06a;font-size:12.5px}.exit b{color:var(--y);white-space:nowrap}
.tag{display:inline-block;background:var(--y);color:#111;border-radius:4px;padding:0 6px;font-size:11.5px;font-weight:700;margin-left:6px;vertical-align:1px}.tag.r{background:#e8230f;color:#fff}.tag.g{background:var(--g)}
details{margin-top:8px}summary{cursor:pointer;padding:6px 0;font-weight:700}
.it{display:flex;gap:12px;padding:11px 0;border-top:1px solid #343942;align-items:center}.it .pic,.need .pic{flex:none;width:52px;height:52px;background:#0f1114;border:1px solid #3a3f48;border-radius:3px;display:grid;place-items:center;overflow:hidden;font-size:10px;color:var(--d);text-align:center}.pic img{width:100%;height:100%;object-fit:contain}
.it .nm{font-weight:700;font-size:14.5px;color:#fff;cursor:pointer}.it .nm:hover{color:var(--y)}.it .f{flex:1;min-width:0}.it.full{opacity:.55}.maps2{display:flex;flex-wrap:wrap;gap:6px}.bstep{margin-top:7px;font-size:13.5px}
.cnt{display:flex;align-items:center;gap:8px;margin-top:6px}.cnt{white-space:nowrap;font-size:13px}.cnt .b{width:32px;padding:7px 0}.cnt input{width:46px;text-align:center;padding:7px 4px}
.whys{background:var(--c3);border-radius:6px;padding:11px 13px;margin:0 0 10px;font-size:13.5px}.whys div{margin-top:5px}
.sw{display:flex;justify-content:space-between;align-items:center;gap:12px;padding:8px 0;cursor:pointer}.sw u{flex:none;width:42px;height:23px;border-radius:12px;background:#59606b;position:relative;text-decoration:none}.sw u::after{content:'';position:absolute;left:3px;top:3px;width:17px;height:17px;border-radius:50%;background:#fff;transition:left .12s}.sw.on u{background:#2aa36f}.sw.on u::after{left:22px}
#ovMapInfo{display:flex;flex-direction:column;gap:5px}#ovMapInfo>button,#ovMapInfo #lStairs{all:unset;box-sizing:border-box;display:flex;align-items:center;gap:10px;cursor:pointer;background:var(--c3);border-radius:5px;padding:10px 12px;font:600 14px Bahnschrift,'Segoe UI',sans-serif;border:1px solid transparent}#ovMapInfo>button:hover{background:#2f343c}#ovMapInfo>button.on{border-color:var(--y);background:#332f1f}
#ovMapInfo .sub{display:none;flex-wrap:wrap;gap:4px;margin:0 0 4px 6px}#ovMapInfo .sub.show{display:flex}#ovMapInfo .sub button{all:unset;box-sizing:border-box;cursor:pointer;display:flex;align-items:center;gap:7px;border:1px solid #4a505a;border-radius:4px;padding:5px 8px;font:600 13px Bahnschrift,'Segoe UI',sans-serif}#ovMapInfo .sub button.on{border-color:#b98a1c;background:#332f1f}#ovMapInfo .key{display:inline-block;flex:none;width:9px;height:9px;border-radius:50%}
#ovPane #quality{position:static!important;display:block!important;background:none;border:0;padding:0;font:inherit;color:inherit}#quality .seg button{border:0}
#ovPane #finder,#ovPane #rKeyBox{border:0;margin:0!important;padding:0}#ovPane #fIn,#ovPane #rKey{font:600 14px Bahnschrift,'Segoe UI',sans-serif!important;background:#111317!important;border:1px solid #343942!important;border-radius:5px;padding:10px 12px!important;color:#fff;margin:0}#ovPane #fSug button{all:unset;cursor:pointer;background:var(--c3);border-radius:4px;padding:8px 11px;font-weight:600}#ovPane #fSug button:hover{background:#343942}#ovPane #fRes{font-size:13.5px}#ovPane #fRes .x{font-size:13px;background:var(--c4);border-radius:4px;padding:7px 11px}
.line{display:flex;gap:10px;justify-content:space-between;padding:8px 10px;margin-top:4px;background:var(--c3);border-radius:5px;cursor:pointer}.line:hover{background:#2f343c}.line.on{outline:2px solid var(--y)}
#ovPills{position:fixed;right:14px;bottom:14px;z-index:30;display:flex;flex-direction:column;align-items:flex-end;gap:8px}#ovPills>div{display:flex;align-items:center;background:var(--c1);border-radius:8px;padding:5px;box-shadow:0 2px 10px #0008}#ovPills button{all:unset;box-sizing:border-box;cursor:pointer;padding:8px 13px;border-radius:5px;font:600 13.5px/1 Bahnschrift,'Segoe UI',sans-serif;white-space:nowrap}#ovPills button:hover{background:#2a2e35}#ovPills button.on{background:var(--y);color:#111}#ovPills [hidden]{display:none!important}#ovPills #floorBar{display:flex;gap:3px}#ovPills #floorBar::before{display:none}#ovPills #help2{padding:7px 11px;font-size:12.5px;color:var(--d)}
#cmpRose{bottom:78px!important;border-color:#2a2e35!important;background:#15171b!important}body.ovFloors #cmpRose,body.ovHelp #cmpRose{bottom:132px!important}body.ovFloors.ovHelp #cmpRose{bottom:184px!important}#ovPane section.show>.row{margin-top:12px}
#ovGo{position:fixed;right:14px;top:12px;z-index:31;background:var(--c1);border-radius:8px;padding:10px 12px;display:flex;align-items:center;gap:14px;box-shadow:0 2px 10px #0008;max-width:min(460px,60vw)}#ovGo[hidden],#ovNote[hidden],#ovHello[hidden]{display:none!important}#ovGo b{font-size:22px;color:var(--y);white-space:nowrap}#ovGo small{display:block;color:var(--d)}#ovGo span{font-weight:700}
#ovKey{position:fixed;left:calc(var(--w) + 14px);bottom:14px;z-index:29;background:var(--c1);border-radius:8px;box-shadow:0 2px 10px #0008;font-size:12px!important;max-width:230px}#ovPane.show~#ovKey{left:calc(var(--w) + var(--p) + 14px)}#ovKey[hidden]{display:none}#ovKey>button{all:unset;box-sizing:border-box;display:block;width:100%;cursor:pointer;padding:8px 12px;font:700 13px/1 Bahnschrift,'Segoe UI',sans-serif}#ovKey>button:hover{color:var(--y)}#ovKey>button::after{content:'▾';float:right;margin-left:14px}#ovKey.shut>button::after{content:'▴'}#ovKey.shut>div{display:none}#ovKey>div{padding:0 12px 9px;max-height:min(34vh,320px);overflow:hidden auto;scrollbar-width:thin;scrollbar-color:#59606b transparent}#ovKey p{display:flex;align-items:center;gap:8px;margin:3px 0 0;line-height:16px}#ovKey i{flex:none;width:16px;height:16px;border-radius:4px;font:700 10px/16px Bahnschrift,'Segoe UI',sans-serif;text-align:center;color:#0b0c0d}#ovKey i.ln{height:5px;border-radius:3px}#ovKey i.ln:not(:empty){height:16px;border-radius:4px}#ovKey p.outs{flex-wrap:wrap;gap:3px 9px}#ovKey p.outs span{display:flex;align-items:center;gap:4px}#ovKey i.rd{border-radius:50%}#poi .ic.ovl{background:none;border:0;box-shadow:none;width:32px;height:32px;position:relative}#poi .ic.ovl svg{display:block;width:32px;height:32px;border-radius:7px;outline:3px solid #ffb300}#poi .ic.ovl b{position:absolute;right:-8px;top:-8px;background:#fff;color:#111;border-radius:8px;min-width:16px;padding:0 3px;box-sizing:border-box;font:700 11px/16px Bahnschrift,'Segoe UI',sans-serif;text-align:center}.onway{display:flex;align-items:center;gap:9px;padding:6px 4px 6px 10px;font-size:13px;cursor:pointer}.onway i{flex:none;width:22px;height:22px}.onway svg{display:block}.onway span{flex:1}.onway .x{font-size:14px;color:var(--d)}#ovKey i.pc{width:20px;height:20px;margin:0 -2px}#ovKey i.pc svg,#ovMapInfo .key.pc svg{display:block;width:100%;height:100%}#ovMapInfo .sub .key.pc:has(svg){width:22px;height:22px;border-radius:0}
#ovNote{position:fixed;left:50%;bottom:24px;transform:translateX(-50%);z-index:60;background:#eef0f3;color:#111;border-radius:6px;padding:10px 16px;font-weight:600;display:flex;gap:14px;align-items:center;box-shadow:0 3px 16px #000a}#ovNote button{all:unset;cursor:pointer;color:#0b5cc4;font-weight:700}
#ovWide{position:fixed;left:var(--w);top:0;right:0;bottom:0;z-index:38;background:var(--c2);display:none;overflow:hidden auto;padding:20px 26px 40px;scrollbar-color:#59606b transparent}#ovWide.show{display:block}#ovWide .head{display:flex;align-items:center;gap:14px;flex-wrap:wrap;margin-bottom:8px}#ovWide .head .x{margin-left:auto}
.cards{display:grid;grid-template-columns:repeat(auto-fill,minmax(258px,1fr));gap:12px;margin-top:14px;align-items:start}.card{background:var(--c3);border-radius:8px;padding:13px;border:2px solid transparent}.card.can{border-color:var(--g)}.card h4{margin:0 0 9px;font-size:16px}.card .seg{margin-bottom:8px}.needs{display:flex;flex-wrap:wrap;gap:7px;margin-top:8px}.need{width:52px;text-align:center;font-size:12px;cursor:pointer}.need.ok{color:var(--g)}
table.l{width:100%;border-collapse:collapse;margin-top:12px}table.l td{padding:8px 10px;border-top:1px solid #343942;vertical-align:middle}table.l tr:hover td{background:#23272d}table.l .pic{width:40px;height:40px}table.l td:first-child{width:52px}.r{text-align:right;white-space:nowrap}
#ovHello{position:fixed;inset:0;z-index:70;background:#000a;display:grid;place-items:center}#ovHello>div{background:var(--c2);border-radius:10px;padding:24px 28px;max-width:520px}#ovHello h2{margin:0 0 10px}#ovHello p{margin:0 0 12px;color:#cfd4da}#ovHello p b{display:block;color:#fff}
#poi .ic.ovq{background:var(--y);color:#111;border-radius:3px;width:24px;height:24px;border:3px solid #111;outline:2px solid var(--y);font:700 13px/1 Bahnschrift,'Segoe UI',sans-serif}#poi .m.ovm{cursor:pointer}#poi .m.ovm.sel .ic{outline-color:#fff}#poi .m.ovm.stop .ic{background:#fff;outline-color:#fff;width:auto;min-width:24px;padding:0 2px}#poi .m.ovm.stop{z-index:2}#poi .m.ovm.off{opacity:.45}#poi .m.ovm.to .ic{background:#e8230f;color:#fff;outline-color:#e8230f}#poi .m.ovm.asks{z-index:9;opacity:1}#poi .ovAsk{position:absolute;left:50%;top:calc(100% + 9px);width:270px;box-sizing:border-box;padding:10px 12px;background:#15181c;color:#eef0f3;border:1px solid #fff3;border-radius:8px;box-shadow:0 3px 16px #000a;font:500 14px/1.35 Bahnschrift,'Segoe UI',sans-serif;white-space:normal;cursor:default}#poi .ovAsk.up{top:auto;bottom:calc(100% + 9px)}#poi .ovAsk>div+div{margin-top:10px;padding-top:10px;border-top:1px solid #fff2}#poi .ovAsk b,#poi .ovAsk small{display:block}#poi .ovAsk small{color:#aab0b8;font-size:13px;margin:2px 0 8px}#poi .ovAsk button{all:unset;cursor:pointer;padding:5px 12px;margin-right:6px;border-radius:5px;background:#fff2;font-weight:600}#poi .ovAsk button:hover{background:#fff4}#poi .ovAsk button.y{background:var(--y);color:#111}#poi .ovAsk button.y:hover{filter:brightness(1.12)}#poi .ic.ovz{background:#d3382c;color:#fff}#poi .ic.ovu{background:#5b8def;color:#fff}
#poi .you.ovMe{z-index:3}#poi .you.ovMe .ic{background:none;border:0;box-shadow:none;width:54px;height:54px}#poi .you.ovMe .ic svg{width:54px;height:54px;display:block;overflow:visible}#poi .you.ovMe .nm{display:block!important;left:50%;top:-6px;transform:translate(-50%,-100%);background:#e8230f;border:0;color:#fff;font:700 13px/1 Bahnschrift,'Segoe UI';padding:5px 9px}
#ovBar button:focus-visible,.b:focus-visible,.x:focus-visible{outline:2px solid #6db3ff;outline-offset:-2px}
body.drilling #ovBar,body.drilling #ovPane,body.drilling #ovWide,body.drilling #ovPills,body.drilling #ovGo,body.drilling #ovKey{display:none!important}`));

  // ==================== the frame ====================
  const ICON = {
    maps: '<path d="M9 4 3 6v14l6-2 6 2 6-2V4l-6 2-6-2zM9 4v14M15 6v14"/>', quests: '<path d="M10 6h11M10 12h11M10 18h11M3 6l1.5 1.5L7 5M3 12l1.5 1.5L7 11M3 18l1.5 1.5L7 17"/>', items: '<path d="m12 3 8 4.5v9L12 21l-8-4.500v-9L12 3zM4 7.500l8 4.500 8-4.500M12 12v9"/>',
    route: '<circle cx="5" cy="19" r="2"/><circle cx="19" cy="5" r="2"/><path d="M7 19h8a4 4 0 0 0 0-7H9a3.500 3.500 0 0 1 0-7h8"/>', find: '<circle cx="10.500" cy="10.500" r="6.500"/><path d="m20.500 20.500-5.300-5.300"/>', stash: '<path d="M3 8h18v12H3zM5 8V4h14v4M9.500 12h5"/>', hideout: '<path d="M3 11 12 4l9 7M5 10v10h14V10M10 20v-6h4v6"/>',
    layers: '<path d="m12 3 9 5-9 5-9-5 9-5zM3 12.500l9 5 9-5M3 17l9 5 9-5"/>', quiz: '<circle cx="12" cy="12" r="7"/><circle cx="12" cy="12" r="2.500"/><path d="M12 2v4M12 18v4M2 12h4M18 12h4"/>', settings: '<path d="M3 6h10M19 6h2M3 12h2M11 12h10M3 18h8M17 18h4"/><circle cx="16" cy="6" r="2.500"/><circle cx="8" cy="12" r="2.500"/><circle cx="14" cy="18" r="2.500"/>' };
  const bar = el('div'), pane = el('div'), wide = el('div'), logo = el('div', 'logo'), paneTitle = el('h2'), body = el('div', 'body'), foot = el('div', 'foot');
  bar.id = 'ovBar'; pane.id = 'ovPane'; wide.id = 'ovWide'; bar.append(logo);
  const grip = el('i', 'grip'); grip.title = 'Drag to make this wider or narrower. Double-click for the normal size';
  pane.append(el('div', 'top', paneTitle, el('span', '', btn('⧉', 'x', () => pop(tab), 'Open this in its own window'), btn('✕', 'x', () => open(''), 'Close'))), body, foot, grip);
  const widen = w => { w = Math.round(Math.max(270, Math.min(w, innerWidth - 200))); document.documentElement.style.setProperty('--p', w + 'px'); return w; };
  if (+keep.get('ovWidth', 0)) widen(+keep.get('ovWidth', 0));
  grip.onpointerdown = e => { e.preventDefault(); grip.setPointerCapture(e.pointerId); const off = pane.getBoundingClientRect().right - e.clientX; grip.onpointermove = m => keep.set('ovWidth', widen(m.clientX + off - pane.getBoundingClientRect().left)); };
  grip.onpointerup = grip.onlostpointercapture = () => { grip.onpointermove = null; };
  grip.ondblclick = () => keep.set('ovWidth', widen(336));
  document.body.append(bar, pane, wide);
  const PANES = { maps: 'Maps', quests: 'Quests', items: 'Items you need', route: 'Route', find: 'Find', layers: 'Layers', settings: 'Settings' }, WIDE = ['hideout', 'stash', 'allquests'];
  const tabs = {}, sec = {}; let tab = '', S = null; const D = {};
  // A panel can be a window of its own: the same elements, moved to that window. pops: panel -> { win, body, foot }
  const pops = new Map(), on = k => tab === k || pops.has(k), box = k => pops.get(k)?.body || body;
  document.getElementById = id => { let e = Document.prototype.getElementById.call(document, id); if (!e) for (const p of pops.values()) if ((e = p.root.querySelector('#' + id))) break; return e; };
  for (const k in PANES) body.append(sec[k] = el('section'));
  for (const [k, name] of [['maps', 'Maps'], ['quests', 'Quests'], ['items', 'Items'], ['route', 'Route'], ['find', 'Find'], ['stash', 'Stash'], ['hideout', 'Hideout'], ['layers', 'Layers'], ['', ''], ['quiz', 'Quiz'], ['settings', 'Settings']]) {
    if (!k) { bar.append(el('div', 'gap')); continue; }
    const b = tabs[k] = el('button'); b.innerHTML = `<svg viewBox="0 0 24 24">${ICON[k]}</svg>${name}`; bar.append(b);
    b.onclick = () => { if (k === 'quiz') { open(''); $('bDrill').click(); } else open(k === tab ? '' : k); };
  }
  const badge = el('em'); badge.hidden = true; tabs.quests.append(badge);
  function open(t) {
    if (pops.has(t)) { pops.get(t).win.focus(); return; }
    tab = t; const w = WIDE.includes(t);
    for (const k in tabs) tabs[k].classList.toggle('on', k === t || (k === 'quests' && t === 'allquests'));
    for (const k in sec) sec[k].classList.toggle('show', k === t || pops.has(k));
    pane.classList.toggle('show', !!t && !w); wide.classList.toggle('show', w); paneTitle.textContent = PANES[t] || ''; body.scrollTop = 0; wide.scrollTop = 0;
    keep.set('ovTab', t); wants(); if (w) wide.replaceChildren(el('p', 'dim', 'Loading...')); feet(); if (D[t]) draw[t]?.();
  }
  // The Quests panel has two faces: what to pack for a map before a raid, and the quests on the shown map. A raid that starts or ends turns it
  let packing = false; const atPack = () => packing && on('quests');
  function turnQuests(pack) { if (packing === pack) return; packing = pack; wants(); feet(); if (S) drawQuests(); if (on('quests')) box('quests').scrollTop = 0; }
  function openQuests() { turnQuests(false); open('quests'); }
  const wants = () => send('want', { id: [tab, ...pops.keys()].map(t => t === 'quests' && packing ? 'bring' : t).filter(t => t === 'items' || t === 'bring' || WIDE.includes(t)).join() });
  function feet() { feetOf(tab, foot); for (const [k, p] of pops) feetOf(k, p.foot); }
  function feetOf(tab, foot) {
    foot.replaceChildren();
    if (tab === 'quests') foot.append(btn('All quests', 'b', () => open('allquests')), !packing && btn('Route all quests', 'b', () => planAll()) || '');
    else if (tab === 'items') foot.append(btn('My hideout', 'b', () => open('hideout')), btn('My stash', 'b', () => open('stash')));
    else if (tab === 'maps') foot.append(btn('Use the 2D map', 'b', () => send('flat'), 'The flat map with mines, spawns and loot. Its yellow button brings you back here'));
  }
  const savePops = () => keep.set('ovPops', [...pops.keys()].join());
  function fillPop(k, p) {
    const d = p.win.document; if (d.body.contains(p.root)) return; d.title = PANES[k];
    d.head.replaceChildren(...[...document.querySelectorAll('style')].map(s => d.importNode(s, true))); d.body.className = 'ovPop'; d.body.replaceChildren(p.root);
  }
  function pop(k) {
    if (!PANES[k] || pops.has(k)) return; const win = window.open('', 'ov-' + k, 'popup,width=380,height=720'); if (!win) return say('The window could not be opened.');
    const p = { win, body: el('div', 'body'), foot: el('div', 'foot'), root: el('div', 'show') }; p.root.id = 'ovPane';
    p.root.append(el('div', 'top', el('h2', '', PANES[k]), btn('Put back', 'b s', () => dock(k), 'Back into the main window')), p.body, p.foot);
    pops.set(k, p); p.body.append(sec[k]); if (tab === k) open(''); sec[k].classList.add('show'); fillPop(k, p);
    // The window may still be loading its empty page, which would wipe what is in it
    for (const ms of [60, 250, 800, 2000]) setTimeout(() => { if (pops.get(k) === p && !win.closed) try { fillPop(k, p); listen(win); } catch (e) { } }, ms);
    listen(win); savePops(); wants(); feet(); if (D[k]) draw[k]?.();
  }
  function dock(k, quiet) { const p = pops.get(k); if (!p) return; pops.delete(k); body.append(sec[k]); sec[k].classList.remove('show'); savePops(); if (!p.win.closed) p.win.close(); if (quiet) { wants(); feet(); } else open(k); }
  const note = el('div'); note.id = 'ovNote'; note.hidden = true; document.body.append(note); let noteT = 0;
  function say(text, action, act) { note.replaceChildren(el('span', '', text)); if (action) note.append(btn(action, '', () => { note.hidden = true; act(); })); note.hidden = false; clearTimeout(noteT); noteT = setTimeout(() => note.hidden = true, action ? 9000 : 4500); }
  const segs = (list, now, pick, cls) => { const s = el('div', 'seg ' + (cls || '')); for (const [id, name, dot] of list) { const b = btn(name, id === now ? 'on' : '', () => pick(id)); if (dot) b.prepend(el('i')); s.append(b); } return s; };
  const who = () => segs([['regular', 'PvP'], ['pve', 'PvE'], ['pvpseason', 'Seasonal']].map(c => [...c, c[0] === S.played]), S.current, id => send('look', { id }));
  const meters = d => Math.round(d) + ' m';

  // Pictures of items: kept by the overlay, and asked for when they are not there yet
  const waiting = new Map();
  function pic(id, name) {
    const box = el('div', 'pic', (name || '').slice(0, 9)); if (!id) return box;
    const img = el('img'); img.loading = 'lazy'; img.alt = ''; const src = 'https://icons3d.example/' + id + '.webp';
    img.onload = () => { for (const n of [...box.childNodes]) if (n !== img) n.remove(); img.style.position = ''; };
    img.onerror = () => { if (img.dataset.asked) return; img.dataset.asked = 1; if (!waiting.has(id)) waiting.set(id, []); waiting.get(id).push(() => { img.src = src + '?1'; }); send('icon', { id }); };
    img.src = src; box.append(img); return box;
  }

  // ==================== his buttons, in their new places ====================
  const pills = el('div'), floors = el('div'), views = el('div'), help = el('div'); pills.id = 'ovPills'; help.append(el('span', '', '')); help.firstChild.id = 'help2'; help.hidden = true;
  if ($('floorBar')) floors.append($('floorBar')); if ($('bPlan')) floors.append($('bPlan')); if ($('bSplit')) floors.append($('bSplit'));
  for (const id of ['bWalk', 'bFly', 'bThru', 'bTop', 'bTilt', 'bReset']) if ($(id)) views.append($(id));
  for (const b of [...$('tools').children]) if (/float/i.test(b.textContent)) floors.append(b);
  pills.append(help, floors, views); document.body.append(pills);
  // Walk and Fly take the mouse, like a game: moving it looks around, Esc gives it back, a click on the map takes it again
  let stick = keep.get('ovStick', '1') === '1', freedAt = 0; const held = () => document.pointerLockElement === canvas, quiz = () => document.body.classList.contains('drilling');
  const stickBtn = btn('Lock mouse', '', () => { stick = !stick; keep.set('ovStick', stick ? '1' : '0'); stickBtn.classList.toggle('on', stick); canvas.focus(); if (stick) hold(); helpText(); }, 'Moving the mouse looks around without holding a button. Esc gives the mouse back');
  stickBtn.id = 'bStick'; stickBtn.classList.toggle('on', stick); stickBtn.hidden = true; $('bThru').after(stickBtn);
  // On foot you come closer to walls than the 0.3 m from which he draws, which cut holes in them
  let nearest = .08; const nearUsual = camera.near;
  function helpText() {
    const n = walking ? nearest : nearUsual; if (camera.near !== n) { camera.near = n; camera.updateProjectionMatrix(); }
    stickBtn.hidden = !walking || quiz(); let t = $('help').textContent;
    if (walking && stick) t = held() ? t.replace('drag to look', 'mouse to look').replace('Esc back', 'Esc frees the mouse') : t.replace('drag to look', 'click the map to look around').replace('Esc back', 'Esc leaves'); $('help2').textContent = t;
  }
  // The browser refuses for about a second after Esc, so it is tried once more
  async function hold(again) {
    if (!walking || !stick || held() || quiz() || document.hidden) return;
    try { await canvas.requestPointerLock(); } catch (e) { if (!again) setTimeout(() => hold(true), 1300); }
  }
  const letGo = () => { if (held() && !quiz()) document.exitPointerLock(); };
  $('bWalk').addEventListener('click', () => hold()); const leaveWalk = exitWalk; exitWalk = () => { leaveWalk(); letGo(); };
  document.addEventListener('pointerlockchange', () => { if (!held()) { freedAt = performance.now(); drag = null; } if (!quiz()) helpText(); });
  document.addEventListener('visibilitychange', () => { if (document.hidden) letGo(); });
  addEventListener('mousemove', e => {
    if (!walking || quiz() || !held() || Math.abs(e.movementX) > 250 || Math.abs(e.movementY) > 250) return;
    yaw -= e.movementX * .0021; pitch = Math.max(-1.4, Math.min(1.4, pitch - e.movementY * .0021));
  }, true);
  // While it is taken the pointer stays where it was, so a click there must not press anything
  for (const k of ['pointerdown', 'pointerup', 'click', 'auxclick']) addEventListener(k, e => { if (walking && held() && !quiz() && e.isTrusted) { e.stopImmediatePropagation(); e.preventDefault(); } }, true);
  canvas.addEventListener('click', () => hold());
  // The Esc that gives the mouse back does not also leave Walk
  addEventListener('keydown', e => { if (e.code !== 'Escape' || !walking || quiz() || !(held() || performance.now() - freedAt < 300)) return; e.stopImmediatePropagation(); letGo(); }, true);
  // His loop draws without a break on foot. While you are in the game it rests, and draws only what changed, such as a new screenshot
  const drawFrame = frame; frame = () => {
    if (!walking || quiz() || document.hasFocus() || PERF.dirty > 0) return drawFrame();
    clock.getDelta(); requestAnimationFrame(frame);
  };
  addEventListener('blur', () => { letGo(); window.__wake?.(2); });
  let shownFloors = null; const floorsShown = () => { const on = [...floors.querySelectorAll('button')].some(b => !b.hidden); if (on === shownFloors) return; shownFloors = on; floors.hidden = !on; floors.style.display = on ? '' : 'none'; document.body.classList.toggle('ovFloors', on); };
  floorsShown(); new MutationObserver(floorsShown).observe(floors, { subtree: true, childList: true, attributes: true, attributeFilter: ['hidden'] });
  new MutationObserver(() => { const w = !$('bFly').hidden; help.style.display = w ? '' : 'none'; document.body.classList.toggle('ovHelp', w); helpText(); }).observe($('help'), { childList: true }); help.style.display = 'none'; help.hidden = false;

  // ---------- layers ----------
  const sw = (name, get, set, tip) => { const r = el('div', 'sw', el('span', '', name), el('u')); r.title = tip || ''; r.show = () => r.classList.toggle('on', !!get()); r.onclick = () => { set(!get()); r.show(); }; r.show(); return r; };
  let questsOn = true, names = keep.get('ovNames', '0') === '1', rooms = keep.get('ovRooms', '0') === '1';
  const hasPlaces = !!window.__places && !!(data.places || []).length, hasLabels = !!(data.labels || []).length;
  function setNames() { if (hasPlaces) window.__places(names); else if (window.__places) window.__places(false); showLabels = hasPlaces ? rooms : names; window.__wake?.(6); }
  setNames();
  const L = sec.layers; L.append(el('h3', '', 'Show on the map'));
  L.append(sw('Your quests', () => questsOn, v => { questsOn = layerOn.ovq = v; window.__wake?.(6); }));
  if (hasPlaces || hasLabels) L.append(sw('Place names', () => names, v => { names = v; keep.set('ovNames', v ? '1' : '0'); setNames(); }, 'The names of places, with their rings and beams'));
  if (hasPlaces && hasLabels) L.append(sw('Rooms and buildings', () => rooms, v => { rooms = v; keep.set('ovRooms', v ? '1' : '0'); setNames(); }));
  if ($('bTrees')) L.append(sw('Trees', () => $('bTrees').classList.contains('on'), () => $('bTrees').click()));
  const zonesSw = sw('Mines and sniper zones', () => layerOn.ovz, v => { layerOn.ovz = v; zoneGrp.visible = v; keep.set('ovZones', v ? '1' : '0'); window.__wake?.(6); }), unSw = sw('UN soldiers', () => layerOn.ovu, v => { layerOn.ovu = v; keep.set('ovUn', v ? '1' : '0'); window.__wake?.(6); });
  // Pictures instead of his letters for loot, drawn on a 24 by 24 field; where shapes overlap there is a hole. Containers are square, loose loot is round
  const LOOT_PIC = {
    c_bag: 'M2 13q0-3.5 3.5-3.5h13q3.5 0 3.5 3.5v2.5q0 3.5-3.5 3.5h-13Q2 19 2 15.5zM6.500 9.500Q7 4 12 4t5.500 5.500h-1.700Q15.500 5.700 12 5.700T8.200 9.500zM6.500 9.500h1.500V19H6.500zM16 9.500h1.500V19H16z',
    c_case: 'M3 8.5Q3 7 4.5 7h15Q21 7 21 8.5v9q0 1.5-1.5 1.5h-15Q3 19 3 17.5zM8.5 7V5q0-1 1-1h5q1 0 1 1v2h-1.6V5.6h-3.8V7zM3 12h3.5v1.3H3zM9.5 12h5v1.3h-5zM17.5 12H21v1.3h-3.5z',
    c_tool: 'M5.5 8h13l2.5 3.5H3zM3 12.7h7v2h4v-2h7V19H3zM8 8V5h8v3h-1.7V6.6H9.7V8z',
    c_weapon: 'M2 6.5h20v11.5H2zM4 11h11.5v-1H17v1h3v1.3h-5l-.6 1.3h-2l-.5 2.3H9.8l.4-2.3H8.5L6 15.4H4z',
    c_ammo: 'M3 11h18v8.5H3zM3 14.6h18v1.2H3zM5.3 10V6.5q1.4-3 2.8 0V10zM10.6 10V6.5q1.4-3 2.8 0V10zM15.9 10V6.5q1.4-3 2.8 0V10z',
    c_grenade: 'M12 9a5.8 6 0 1 0 .01 0zM9.8 5h4.4v3H9.8zM15 5h2.8l2.4 5.2-1.5.7-2-4.2H15z',
    c_cash: 'M6 3.5h8V7H6zM5 8h14l2 6H3zM3 15h18v5H3zM10 16.8h4V18h-4zM7.3 9.7h2v1.5h-2zM11 9.7h2v1.5h-2zM14.7 9.7h2v1.5h-2z',
    c_files: 'M5 3h14v18H5zM5 8.5h14v1H5zM5 14.5h14v1H5zM10 5.2h4v1.3h-4zM10 11.3h4v1.3h-4zM10 17.5h4v1.3h-4z',
    c_garbage: 'M9.5 3h5l-1.3 3q5.8 3 5.8 9 0 6-7 6t-7-6q0-6 5.8-9zM9.5 6.6h5v1.1h-5z',
    c_gunrack: 'M1.5 9.5H15V8h1.6v1.5h6v2h-6.2l-.8 1.9h-2.7l-.8 4.2H9.3l.7-4.2H8l-3.5 3h-3z',
    c_gunsafe: 'M4 3h16v18H4zM8.8 5h1.6v7.5h1.5v2h-1.5V19H7.8v-6l1-1zM16 10.2a1.7 1.7 0 1 0 .01 0z',
    c_jacket: 'M8 3l4 3 4-3 4.5 3L22 14l-3 .8-1-4V21H6V10.8l-1 4L2 14l1.5-8zM11.4 8.5h1.2V21h-1.2z',
    c_med: 'M3 7h18v13H3zM8.5 7V4h7v3h-1.6V5.6h-3.8V7zM10.7 9.5h2.6v2.7H16v2.6h-2.7v2.7h-2.6v-2.7H8v-2.6h2.7z',
    c_medbag: 'M6 8q0-5 6-5t6 5l1.5 10q.3 3-2 3h-11q-2.3 0-2-3zM10.7 9.5h2.6v2.7H16v2.6h-2.7v2.7h-2.6v-2.7H8v-2.6h2.7z',
    l_med: 'M9 3h6v6h6v6h-6v6H9v-6H3V9h6z',
    c_other: 'M12 2.5L21 7l-9 4.5L3 7zM3 8.6l8.2 4.1v8.8L3 17.4zM21 8.6l-8.2 4.1v8.8l8.2-4.1z',
    c_supply: 'M3 10q0-7 9-7t9 7q-2.3-1.8-4.5 0-2.2-1.8-4.5 0-2.3-1.8-4.5 0Q5.3 8.2 3 10zM4 10.7l4.6 4.5H10l-4.6-4.5zM20 10.7l-4.6 4.5H14l4.6-4.5zM8 15.7h8V21.5H8z',
    c_pc: 'M6.5 2.5h11v19h-11zM8.8 5h6.4v1.3H8.8zM8.8 7.8h6.4v1.3H8.8zM12 13.5a2 2 0 1 0 .01 0z',
    c_safe: 'M3 4h18v15H3zM5 19h3v2H5zM16 19h3v2h-3zM12 7a4.5 4.5 0 1 0 .01 0zM12 9.3a2.2 2.2 0 1 0 .01 0z',
    c_body: 'M12 3q8 0 8 7.5 0 3.5-3 5V20H7v-4.5q-3-1.5-3-5Q4 3 12 3zM8.5 8.6a2.2 2.2 0 1 0 .01 0zM15.5 8.6a2.2 2.2 0 1 0 .01 0zM12 13l1.3 2.2h-2.6zM9.8 17.5h1.1V20H9.8zM13.1 17.5h1.1V20h-1.1z',
    c_barrel: 'M6 3h12v3H6zM6.8 7h10.4v4H6.8zM6 12h12v4H6zM2 17.5h20V20H2z',
    c_ground: 'M2 20q3-9 10-9t10 9zM10.7 2.5h2.6V6h2.5L12 9.8 8.2 6h2.5z',
    l_weapon: 'M2.5 7h18v4.2h-7.8q0 3-3 3H8.8L7.3 19.5H3.2L4.8 11.2H2.5z',
    l_ammo: 'M6 9q0-4 2.5-6Q11 5 11 9v7.5H6zM6 18h5v2.5H6zM13 9q0-4 2.5-6Q18 5 18 9v7.5h-5zM13 18h5v2.5h-5z',
    l_barter: 'M7 4h10l4.5 6L12 21 2.5 10zM5 9.5h14v1.2H5z',
    l_food: 'M5 3h1.3v5h1V3h1.4v5h1V3H11v6.5q0 1.8-1.7 2.2V21H6.7v-9.3Q5 11.3 5 9.5zM19 3v18h-2.5v-7H15V9q0-5 4-6z',
    l_gear: 'M6 3h3q0 4 3 4t3-4h3v5l2 2v11H4V10l2-2zM7 14h4v4H7zM13 14h4v4h-4z',
    l_info: 'M5 3h9l5 5v13H5zM8 10.3h8v1.3H8zM8 13.4h8v1.3H8zM8 16.5h5v1.3H8z',
    l_key: 'M8 7a5 5 0 1 0 4.7 6.7H15v3h2.5v-3H19v3h2.5V11h-8.8A5 5 0 0 0 8 7zM8 10.3a1.7 1.7 0 1 0 .01 0z',
    l_map: 'M3 5.5l5.5-2v15L3 20.5zM9.5 3.5l5 2v15l-5-2zM15.5 5.5l5.5-2v15l-5.5 2z',
    l_mod: 'M10.5 2.5h3l.5 2.7 1.7.7L18 4.4l2.1 2.1-1.5 2.3.7 1.7 2.7.5v3l-2.7.5-.7 1.7 1.5 2.3-2.1 2.1-2.3-1.5-1.7.7-.5 2.7h-3l-.5-2.7-1.7-.7L6 20.6l-2.1-2.1 1.5-2.3-.7-1.7-2.7-.5v-3l2.7-.5.7-1.7-1.5-2.3L6 4.4l2.3 1.5 1.7-.7zM12 9a3.5 3.5 0 1 0 .01 0z',
    l_money: 'M2 6.5h20v11.5H2zM12 9.2a3 3 0 1 0 .01 0zM4 8.5h2.2v2H4zM17.8 14h2.2v2h-2.2z',
    l_quest: 'M9.7 3h4.6l-.8 11h-3zM12 16a2.3 2.3 0 1 0 .01 0z',
    l_special: 'M7 8h10v13.5H7zM14.3 2.5h1.9V8h-1.9zM9 10h6v3.5H9zM9 15.3h6v1.2H9zM9 18h6v1.2H9z'
  };
  const lootTile = k => k[0] === 'l' ? 'M12 0a12 12 0 1 0 .01 0z' : 'M4 0h16q4 0 4 4v16q0 4-4 4H4q-4 0-4-4V4q0-4 4-4z';
  const lootSvg = k => '<svg viewBox="0 0 24 24"><path d="' + lootTile(k) + '" fill="' + LTK[k][1] + '"/><path d="' + LOOT_PIC[k] + '" fill="#0b0c0d" fill-rule="evenodd" transform="translate(1 1) scale(.92)"/></svg>';
  const lootPics = new Map();
  function lootPic(k, px) {
    const id = k + px; let c = lootPics.get(id); if (c) return c; if (lootPics.size > 600) lootPics.clear();
    c = document.createElement('canvas'); c.width = c.height = px; const g = c.getContext('2d'), s = px / 28; g.scale(s, s); g.translate(2, 2); const tile = new Path2D(lootTile(k));
    g.lineWidth = 3.4; g.strokeStyle = '#0b0c0d'; g.stroke(tile); g.fillStyle = LTK[k][1]; g.fill(tile); g.translate(1, 1); g.scale(.92, .92); g.fillStyle = '#0b0c0d'; g.fill(new Path2D(LOOT_PIC[k]), 'evenodd'); lootPics.set(id, c); return c;
  }
  // His loop asks LOOT_ON for each mark right before it draws it, which tells the kind. 26 px close by, down to 15 px from far away
  const lootCtx = $('lootC').getContext('2d'); let lootKind = '', lootPx = 26, seenFrom = 0; const lootSeen = new Set(); // The kinds in view, right of the panel
  function withPics(draw) {
    const d = walking ? 0 : camera.position.distanceTo(controls.target); lootPx = Math.round(Math.max(15, Math.min(26, 26 * 120 / Math.max(d, 1))));
    lootSeen.clear(); LOOT_ON.has = k => { lootKind = k; return Set.prototype.has.call(LOOT_ON, k); };
    lootCtx.drawImage = (img, x, y) => {
      if (x > seenFrom * $('lootC').width / innerWidth) lootSeen.add(lootKind);
      const put = CanvasRenderingContext2D.prototype.drawImage; if (!LOOT_PIC[lootKind] || !LTK[lootKind]) return put.call(lootCtx, img, x, y);
      const D = $('lootC').width / innerWidth, px = Math.round(lootPx * D), off = (px - 18 * D) / 2; put.call(lootCtx, lootPic(lootKind, px), Math.round(x - off), Math.round(y - off));
    };
    try { draw(); } finally { delete LOOT_ON.has; delete lootCtx.drawImage; }
  }
  // Loot around you while his loot layer for the whole map is off: the kinds picked in that layer, close to your height
  let nearOn = keep.get('ovNear', '1') === '1', nearAt = null, nearOf = 0, nearList = [], nearNow = false; const NEAR = 60;
  const nearSw = sw('Loot near you', () => nearOn, v => { nearOn = v; keep.set('ovNear', v ? '1' : '0'); window.__wake?.(6); }, 'Loot spots within ' + NEAR + ' m of you');
  function nearLoot() {
    if (nearAt !== me || nearOf !== LOOTM.length) { nearAt = me; nearOf = LOOTM.length; nearList = !me ? [] : LOOTM.filter(m => Math.hypot(m.p[0] - me.x, m.p[2] - me.z) < NEAR && Math.abs(m.p[1] - (me.y ?? m.p[1])) < 8); }
    return nearList;
  }
  const nearStart = () => { if (nearNow || !nearOn || !me || layerOn.loot || window.__fx?.on || !nearLoot().length) return; nearNow = true; layerOn.loot = true; LOOTM[Symbol.iterator] = () => nearList[Symbol.iterator](); };
  const nearEnd = () => { if (!nearNow) return; nearNow = false; layerOn.loot = false; delete LOOTM[Symbol.iterator]; };
  const drawLoot = LC.draw; LC.draw = () => { nearStart(); try { withPics(drawLoot); } finally { nearEnd(); } };
  // His own hover and click texts only work while that layer is on
  for (const k of ['pointermove', 'click']) { addEventListener(k, nearStart, true); addEventListener(k, nearEnd); }
  // The kinds worth a detour, with what each is worth when it is there
  const GOOD = new Map([['c_safe', 6], ['c_gunsafe', 6], ['c_weapon', 3], ['c_gunrack', 3], ['c_supply', 3], ['c_pc', 2.5], ['c_med', 2], ['c_barrel', 2], ['c_ground', 2], ['c_medbag', 1.5], ['c_ammo', 1.5]]);
  // The kinds you pick stay picked: his own choice starts over with every map
  let pickT = 0, lootPicks = {}; try { lootPicks = JSON.parse(keep.get('ovLoot', '{}')) || {}; } catch (e) { }
  const kindButtons = new Map(), pickKinds = want => { for (const [k, b] of kindButtons) if (LOOT_ON.has(k) !== want(k)) b.click(); showPicks(); };
  const goodBtn = btn('Good loot only', 'b s', () => pickKinds(k => GOOD.has(k)), 'Safes, weapon boxes, gun racks, PCs, medical, ammo, supply crates and stashes'), boxBtn = btn('All containers', 'b s', () => pickKinds(k => k[0] === 'c'));
  function showPicks() { const is = want => kindButtons.size > 0 && [...kindButtons.keys()].every(k => LOOT_ON.has(k) === want(k)); goodBtn.classList.toggle('y', is(k => GOOD.has(k))); boxBtn.classList.toggle('y', is(k => k[0] === 'c')); window.__wake?.(6); }
  L.append(zonesSw, unSw, nearSw, el('div', 'duo', goodBtn, boxBtn), el('h3', '', 'Spawns, bosses, exits and loot'));
  const info = el('div'); info.id = 'ovMapInfo'; for (const n of [...$('layers').querySelector('.row').children]) info.append(n); if ($('lStairs')) info.append($('lStairs')); L.append(info); if ($('lNote')) { $('lNote').className = 'dim'; L.append($('lNote')); }
  L.append(el('h3', '', 'How it looks'), sw('Dark background', () => $('bDark').classList.contains('on') || !!window.__dark && window.__dark === true, () => $('bDark').click()));
  if ($('quality')) L.append($('quality'));
  if (!!layerOn.exfil !== (keep.get('ovExits', '1') !== '0')) $('lExfil')?.click();
  $('lExfil')?.addEventListener('click', () => setTimeout(() => keep.set('ovExits', layerOn.exfil ? '1' : '0')));

  // ---------- mine and sniper zones, UN soldiers ----------
  const zoneGrp = new THREE.Group(); scene.add(zoneGrp); layerOn.ovz = keep.get('ovZones', '0') === '1'; layerOn.ovu = keep.get('ovUn', '0') === '1'; zoneGrp.visible = layerOn.ovz; zonesSw.show(); unSw.show();
  let extraFor = '', extraMk = [];
  const dropMarks = list => { for (const m of list) { m.d.remove(); const i = mk.indexOf(m); if (i >= 0) mk.splice(i, 1); } list.length = 0; };
  function drawExtra(x) {
    if (extraFor === x.map) return; extraFor = x.map; dropMarks(extraMk);
    zonesSw.style.display = x.zones.length ? '' : 'none'; unSw.style.display = x.un.length ? '' : 'none';
    const grab = () => { extraMk.push(mk[mk.length - 1]); };
    for (const z of x.zones) {
      addMark('ovz', '', [z.x, heightAt(z.x, z.z), z.z], z.sniper ? 'Sniper zone' : 'Mines', z.sniper ? '⌖' : '!', '', 'ovz', true, z.sniper ? 'Sniper zone: you get shot here' : 'Minefield'); grab();
      if (z.line.length < 3) continue;
      const pts = []; z.line.forEach((a, i) => { const b = z.line[(i + 1) % z.line.length], n = Math.max(1, Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1]) / 6)); for (let k = 0; k < n; k++) { const px = a[0] + (b[0] - a[0]) * k / n, pz = a[1] + (b[1] - a[1]) * k / n; pts.push(new THREE.Vector3(px, heightAt(px, pz) + 1.2, pz)); } });
      pts.push(pts[0].clone()); const line = new THREE.Line(new THREE.BufferGeometry().setFromPoints(pts), new THREE.LineBasicMaterial({ color: 0xff4530, depthTest: false, transparent: true, opacity: .9, fog: false })); line.renderOrder = 8; line.frustumCulled = false; zoneGrp.add(line);
    }
    const UN = { soldier: 'UN soldier', response: 'UN response team', sniper: 'UN sniper', security: 'UN security' };
    for (const u of x.un) { addMark('ovu', '', [u.x, heightAt(u.x, u.z), u.z], UN[u.kind] || 'UN', 'U', '', 'ovu', true, (UN[u.kind] || 'UN') + ' can be here'); grab(); }
    window.__wake?.(6);
  }

  // ==================== routes ====================
  // to = what the line leads to: {kind, name, q (quest id), t (step text), d}
  let to = null; const go = el('div'); go.id = 'ovGo'; go.hidden = true; document.body.append(go);
  const wayInfo = () => { const t = $('rHint').textContent; const i = t.indexOf('. Routes stay'); return i > 0 ? t.slice(0, i + 1) : t; };
  function leadTo(target, p) { to = target; oneLine(); setMode('spot'); window.__goalName = target.name; window.__keyGoal?.(null); setGoal(p[0], p[2], p[1]); markTo(); drawGo(); if (S && !S.plan) planTour(); if (!me && !target.stop) say('The way appears after a raid screenshot, or when you click the middle mouse button where you are.'); }
  function clearWay() { to = null; stopPick(); $('rRes').hidden = true; window.__rid = (window.__rid | 0) + 1; wipeRoute(); routeGrp.clear(); routes = {}; goal = null; layerOn.goal = false; exSel.value = ''; window.__keyGoal?.(null); markTo(); drawGo(); if (S && !S.plan && tour) planTour(); window.__wake?.(6); }
  function markTo() { for (const m of marks) m.d.classList.toggle('to', !!to?.q && m.sub === to.q && (!to.t || m.step === to.t) && (!to.p || same(m.p, to.p))); layerOn.goal = !!goal && !to?.q && mode === 'spot'; }
  function stepOf(q, t) { const Q = S.quests.find(x => x.id === q); return Q && [Q, Q.steps.find(s => s.text === t)]; }
  function toQuest(q, s, p) { if (s?.spots.length) leadTo({ kind: 'Quest', name: q.name, q: q.id, t: s.text, p, stop: !!p }, p || near(s.spots)); }
  function toExit(x, stop) { leadTo({ kind: 'Exit', name: x.name, exit: x.name, stop }, [x.p[0], x.p[1], x.p[2]]); }
  // After a screenshot of the extract list: the way to the closest exit that is sure to work, unless a line already leads to a quest or an exit
  // you chose. A closer one that may need something is offered
  let outFor = '', outAuto = '';
  function wayOut() {
    if (!S.wayOut || S.wayOut === outFor || !me) return; outFor = S.wayOut; if (S.plan || to?.q) return;
    const now = to?.exit && S.exits.find(x => x.name === to.exit); if (now && !now.hostile && to.exit !== outAuto) return;
    const x = S.exits.find(e => e.best); if (!x || x.hostile) return say('Every extract on your list is hostile or unknown.'); if (to?.exit !== x.name) toExit(x); outAuto = x.name;
    const closer = S.exits.filter(e => e.raid && !e.hostile && !e.skip && e !== x && e.note && e.d >= 0 && e.d < x.d), near = closer.find(e => e.note.startsWith('Not on the wiki')) || closer[0];
    if (near) say('Way out: ' + x.name + '. ' + near.name + ' is closer, but: ' + near.note + '.', 'Go there', () => { outAuto = ''; toExit(near); }); else say('Way out: ' + x.name);
  }
  function done() {
    const t = to; if (!t?.q) return clearWay();
    ticked[tickKey({ id: t.q }, { text: t.t })] = Date.now(); saveTicks();
    if (S.plan) { if (me && t.p) setMe(t.p[0], t.p[2], t.p[1]); next(t.q, t.t); } else { clearWay(); say('That step is done.'); }
    drawQuests(); drawMarks();
  }
  // The key for this, pressed in the game. It never clears the way, and what it ticked can be taken back
  function doneKey() {
    const t = to, k = t?.q && tickKey({ id: t.q }, { text: t.t }); if (!k) return say('There is no quest stop to tick off.'); if (ticked[k]) return;
    const plan = S.plan && planSteps(), was = me; done();
    say('Done: ' + t.name, 'Undo', () => { delete ticked[k]; saveTicks(); if (was && me !== was) setMe(was.x, was.z, was.y); if (plan) setPlan(plan); drawQuests(); drawMarks(); });
  }
  // The steps on the route. One that is ticked off, or whose quest is finished, is not
  const planSteps = () => { const l = S?.plan ? S.plan.stops.map(s => ({ q: s.q, t: s.t })) : []; if (S?.plan?.end?.q) l.push({ q: S.plan.end.q, t: S.plan.end.t }); return l.filter(s => { const o = stepOf(s.q, s.t); return o?.[1]?.spots.length && !ticked[tickKey(...o)]; }); };
  let planLead = ''; // Leads to the first stop again when the order changes
  function next(q, t) {
    const rest = planSteps().filter(s => !(s.q === q && s.t === t)), out = rest.length ? null : plan()?.end; setPlan(rest); if (rest.length) return;
    const x = out && !out.q && S.exits.find(e => e.name === out.name); if (x) { toExit(x); say('Last stop done. Now out: ' + x.name + '.'); } else say('That was the last stop of your route.');
  }
  function planAll() { const steps = S.quests.flatMap(openSteps); if (!steps.length) return say('None of your quests has a place on ' + S.mapName + '.'); setPlan(steps); }
  function followPlan() {
    const p = plan(); if (!S.plan) { if (planLead) { planLead = ''; clearWay(); } return; } if (!p || tourBusy) return;
    const f = p.stops[0] || (p.end?.q ? p.end : null), key = f ? f.q + f.t + (f.p || '') : 'end' + p.end?.name; if (key === planLead) return; planLead = key;
    if (f) { const [Q, s] = stepOf(f.q, f.t) || []; if (s) toQuest(Q, s, f.p); }
    else if (p.end) { const x = S.exits.find(e => e.name === p.end.name); if (x) toExit(x, true); }
  }
  // ==================== the best way past several quests ====================
  // S.plan says which steps are on the route. Their order, the place for each and the way out are worked out here on the walking data
  // (0.5 m cells with floors and stairs), in a worker so that the map stays smooth. tour = {key, stops: [{q, t, name, p, leg, path}], end, total}
  let tour = null, tourBusy = false, tourKey = '', tourExit = '', tourBad = false, grid = null, walker = null, walkerT = 0, tourTags = []; const ways = new Map(), walked = new Set();
  let safeWay = keep.get('ovSafe', '0') === '1'; const tourGrp = new THREE.Group(); { const wipe = routeGrp.clear; routeGrp.clear = function () { this.remove(tourGrp); wipe.call(this); this.add(tourGrp); return this; }; routeGrp.add(tourGrp); }
  const WALKER = `let N;onmessage=e=>{const d=e.data;if(d.off){N=d;return;}const {nx:NX,nz:NZ,off,hb,ci,st,out}=N,n=ci.length,G=new Float32Array(n).fill(Infinity),from=new Int32Array(n).fill(-1),done=new Uint8Array(n);
const DR=[-1,1,0,0,-1,-1,1,1],DC=[0,0,-1,1,-1,1,-1,1],nb=new Int32Array(8),W=4,B=96,bk=Array.from({length:B},()=>[]),begin=d.max?d.from:[d.from],max=d.max||Infinity;let left=begin.length;for(const k of begin){G[k]=0;bk[0].push(k);}
for(let q=0;left>0;q++){const l=bk[q%B];for(let i=0;i<l.length;i++){const k=l[i];if(done[k])continue;done[k]=1;const c=ci[k],r=Math.floor(c/NX),cc=c-r*NX,h=hb[k],sk=st[k];let m=0;
for(let d=0;d<8;d++){const rr=r+DR[d],c2=cc+DC[d];nb[d]=-1;if(rr<0||c2<0||rr>=NZ||c2>=NX)continue;const x=rr*NX+c2;let best=-1,bd=99;for(let y=off[x];y<off[x+1];y++){const e=Math.abs(hb[y]-h);if(e<bd&&e<(sk&&st[y]?11:7)){bd=e;best=y;}}nb[d]=best;if(best>=0)m++;}
const wall=1+(8-m)*.06;for(let d=0;d<8;d++){const y=nb[d];if(y<0||done[y])continue;if(d>=4&&(nb[DR[d]<0?0:1]<0||nb[DC[d]<0?2:3]<0))continue;let v=wall+Math.abs(hb[y]-h)*.15;if(out&&out[ci[y]])v+=8;const g=G[k]+(d>=4?1.4142:1)*v;if(g<G[y]&&g<=max){G[y]=g;from[y]=k;bk[Math.floor(g*W)%B].push(y);left++;}}}
left-=l.length;l.length=0;}
const ways=d.to.map(t=>{if(!done[t])return null;const all=[];for(let k=t;k>=0;k=from[k])all.push(k);all.reverse();let len=0;const p=[];for(let i=0;i<all.length;i++){const k=all[i],a=i?all[i-1]:k,dc=ci[k]%NX-ci[a]%NX,dr=Math.floor(ci[k]/NX)-Math.floor(ci[a]/NX),dy=(hb[k]-hb[a])*N.bin;len+=Math.hypot(dc*N.cell,dr*N.cell,dy);if(i%3===0||i===all.length-1||Math.abs(dy)>.05)p.push(k);}return {cost:G[t]*N.cell,len,path:Int32Array.from(p)};});
postMessage({id:d.id,from:d.max?-1:d.from,to:d.to,ways});}`;
  async function loadGrid() {
    if (grid) return grid; const N = await loadNav3(); if (!N) return null; let out = null;
    if (!N.always) try { await loadNav(); out = new Uint8Array(N.nx * N.nz); for (let r = 0; r < N.nz; r++) for (let c = 0; c < N.nx; c++) if (NAV.cls[(r + N.r0) * NW + c + N.c0] === 0) out[r * N.nx + c] = 1; } catch (e) { out = null; }
    return grid = { nx: N.nx, nz: N.nz, off: N.off, hb: N.hb, ci: N.ci, st: N.st, cell: N.cell, bin: N.bin, out };
  }
  // The closest spot that is joined to the rest of the map
  function joined(p) {
    const N = N3, c0 = Math.floor((p[0] - N.x0) / N.cell), r0 = Math.floor((p[2] - N.z0) / N.cell); let best = -1, bd = 1e9;
    for (const R of [16, 60, 240]) {
      for (let r = Math.max(0, r0 - R); r <= Math.min(N.nz - 1, r0 + R); r++) for (let c = Math.max(0, c0 - R); c <= Math.min(N.nx - 1, c0 + R); c++) for (let k = N.off[r * N.nx + c]; k < N.off[r * N.nx + c + 1]; k++) if (N.main[k]) { const d = Math.hypot(c - c0, r - r0) * N.cell + 4 * Math.abs(n3y(k) - p[1]); if (d < bd) { bd = d; best = k; } }
      if (best >= 0 && bd <= R * N.cell) break;
    }
    return best;
  }
  // Several plans can ask at the same time (two quests ticked quickly, a screenshot in between): every answer goes to the one who asked, by its number
  const asked = new Map(); let askNo = 0;
  function walkerOff() { clearTimeout(walkerT); walker?.terminate(); walker = null; }
  // With max, from is a list: the way to each place from the closest of them, at most that far
  function walk(from, to, max) {
    return new Promise((yes, no) => {
      if (!walker) {
        walker = new Worker(URL.createObjectURL(new Blob([WALKER], { type: 'text/javascript' }))); walker.postMessage(grid);
        walker.onerror = e => { walkerOff(); const l = [...asked.values()]; asked.clear(); for (const a of l) a.no(e); };
        walker.onmessage = ({ data }) => {
          if (data.from >= 0) data.to.forEach((t, i) => { if (data.ways[i]) ways.set(data.from + '>' + t, data.ways[i]); }); const a = asked.get(data.id); asked.delete(data.id); a?.yes(data.ways);
          clearTimeout(walkerT); if (!asked.size) walkerT = setTimeout(walkerOff, 60000); // Its copy of the ground is given back when it is not used
        };
      }
      clearTimeout(walkerT); asked.set(++askNo, { yes, no }); walker.postMessage({ id: askNo, from, to, max });
    });
  }
  const way = (a, b) => { const w = ways.get(a + '>' + b); if (w) return w; const v = ways.get(b + '>' + a); return v && { cost: v.cost, len: v.len, path: v.path.slice().reverse() }; };
  // The cheapest order past all stops to one of the ends. stops: a list of places for each, one of which is enough; start is null when it is not known
  function bestOrder(start, stops, ends, cost) {
    const at = stops.flatMap((l, s) => l.map(p => ({ s, p }))), m = at.length, n = stops.length, C = new Float64Array(m * m), first = at.map(a => start == null ? 0 : cost(start, a.p));
    for (let a = 0; a < m; a++) for (let b = 0; b < m; b++) C[a * m + b] = at[a].s === at[b].s ? 0 : cost(at[a].p, at[b].p);
    const out = at.map(a => { let e = -1, c = ends.length ? Infinity : 0; ends.forEach((x, i) => { const d = cost(a.p, x); if (d < c) { c = d; e = i; } }); return { e, c: Number.isFinite(c) ? c : 1e6 }; });
    const result = l => ({ order: l.map(i => at[i]), end: out[l[l.length - 1]].e });
    if (n <= 12) {
      const sets = 1 << n, K = new Float64Array(sets * m).fill(Infinity), B = new Int16Array(sets * m).fill(-1);
      for (let set = 1; set < sets; set++) for (let b = 0; b < m; b++) {
        const bit = 1 << at[b].s; if (!(set & bit)) continue; const rest = set & ~bit; if (!rest) { K[set * m + b] = first[b]; continue; }
        for (let a = 0; a < m; a++) if (rest & (1 << at[a].s)) { const c = K[rest * m + a] + C[a * m + b]; if (c < K[set * m + b]) { K[set * m + b] = c; B[set * m + b] = a; } }
      }
      let set = sets - 1, b = 0; for (let i = 1; i < m; i++) if (K[set * m + i] + out[i].c < K[set * m + b] + out[b].c) b = i;
      const l = []; while (b >= 0) { l.unshift(b); const a = B[set * m + b]; set &= ~(1 << at[b].s); b = a; } return result(l);
    }
    // Too many to try every order: always the closest next one, then parts are turned around or moved while that helps
    const places = stops.map((_, s) => at.map((a, i) => i).filter(i => at[i].s === s));
    const run = order => {
      let c = places[order[0]].map(i => first[i]); const back = [];
      for (let k = 1; k < order.length; k++) { const p = places[order[k - 1]], b = []; c = places[order[k]].map((i, x) => { let v = Infinity; p.forEach((j, y) => { const d = c[y] + C[j * m + i]; if (d < v) { v = d; b[x] = y; } }); return v; }); back.push(b); }
      const z = places[order[order.length - 1]]; let e = 0; c = c.map((v, x) => v + out[z[x]].c); c.forEach((v, x) => { if (v < c[e]) e = x; });
      return { total: c[e], pick: () => { const l = []; let x = e; for (let k = order.length - 1; k >= 0; k--) { l.unshift(places[order[k]][x]); if (k) x = back[k - 1][x]; } return l; } };
    };
    let best = null; for (let begin = -1; begin < Math.min(m, 24); begin++) {
      const left = new Set(stops.keys()), order = []; let last = begin; if (begin >= 0) { order.push(at[begin].s); left.delete(at[begin].s); }
      while (left.size) { let b = -1, bd = Infinity; for (let i = 0; i < m; i++) if (left.has(at[i].s)) { const d = last < 0 ? first[i] : C[last * m + i]; if (b < 0 || d < bd) { bd = d; b = i; } } order.push(at[b].s); left.delete(at[b].s); last = b; }
      let now = run(order).total;
      for (let better = true; better;) {
        better = false;
        const attempt = o => { const t = run(o).total; if (t < now - .01) { now = t; order.splice(0, n, ...o); better = true; } };
        for (let i = 0; i < n; i++) for (let j = i + 1; j < n; j++) attempt([...order.slice(0, i), ...order.slice(i, j + 1).reverse(), ...order.slice(j + 1)]);
        for (let i = 0; i < n; i++) for (let j = 0; j < n; j++) if (i !== j) { const o = order.slice(), [x] = o.splice(i, 1); o.splice(j, 0, x); attempt(o); }
      }
      if (!best || now < best.now) best = { now, order };
    }
    return result(run(best.order).pick());
  }
  const nodeAt = k => { const c = N3.ci[k]; return new THREE.Vector3(N3.x0 + (c % N3.nx + .5) * N3.cell, n3y(k) + .1, N3.z0 + (Math.floor(c / N3.nx) + .5) * N3.cell); };
  // Good loot close to the route: at most 25 m off it on foot, not behind a locked door, and together not much longer than the route itself.
  // tour.loot = [{leg, i (point of that leg), p, text, pic, n, path, extra, ids}]. passed: loot you went by or skipped, until the next raid
  const passed = new Set(), OFF = 25; let detours = keep.get('ovDetour', '1') === '1'; const lootId = l => l.p.join();
  function passLoot(old, here) {
    if (!old?.loot?.length || !here || !old.here || flatWay(here, old.here) < 3) return; const path = (old.stops[0] || old.end)?.path; let j = -1, jd = 30;
    path?.forEach((v, i) => { const d = Math.hypot(v.x - here[0], v.z - here[2]) + 3 * Math.abs(v.y - here[1]); if (d < jd) { jd = d; j = i; } });
    for (const x of old.loot) if ((x.leg === 0 && x.i <= j) || (flatWay(x.p, here) < 8 && Math.abs(x.p[1] - here[1]) < 3)) for (const id of x.ids) passed.add(id);
  }
  async function addLoot(made) {
    const LT = window.__LT; if (!made) return; if (!detours || !LT || !N3 || !grid) { made.loot = []; made.extra = 0; return; }
    // On the way out the other kinds you picked under Layers count as well, and smaller finds are enough. The best still come first
    const leaving = !made.stops.length, worth = k => GOOD.get(k) || (leaving && k[0] === 'c' && LOOT_ON.has(k) ? .6 : 0), least = leaving ? .15 : 1;
    const on = new Map(), near = new Map(), cell = (x, z) => Math.floor(x / OFF) + ',' + Math.floor(z / OFF);
    [...made.stops, ...(made.end ? [made.end] : [])].forEach((s, leg) => s.nodes?.forEach((k, i) => { if (on.has(k)) return; on.set(k, { leg, i }); const v = nodeAt(k), c = cell(v.x, v.z); if (!near.has(c)) near.set(c, []); near.get(c).push(v); }));
    const spots = []; for (const l of LT.pts) {
      const ch = (l.ch ?? 50) / 100, v = worth(l.c) * ch; if (!v || ch < .1 || passed.has(lootId(l))) continue; let ok = false;
      for (let a = -1; a < 2 && !ok; a++) for (let b = -1; b < 2 && !ok; b++) ok = !!near.get(cell(l.p[0] + a * OFF, l.p[2] + b * OFF))?.some(q => Math.abs(q.y - l.p[1]) < 5 && Math.hypot(q.x - l.p[0], q.z - l.p[2]) < OFF);
      if (!ok) continue; const k = joined(l.p), q = k >= 0 && nodeAt(k); if (q && Math.hypot(q.x - l.p[0], q.z - l.p[2]) < 3 && Math.abs(q.y - l.p[1]) < 2.2) spots.push({ l, k, v });
    }
    let got = []; if (spots.length) try { got = await walk([...on.keys()], spots.map(s => s.k), OFF * 3 / grid.cell); } catch (e) { return; }
    let left = []; spots.forEach((s, i) => { const w = got[i]; if (!w || w.len > OFF) return; s.path = [...w.path].map(nodeAt); s.len = w.len; Object.assign(s, on.get(w.path[0])); if (!LOCKS.some(d => s.path.some(q => Math.hypot(q.x - d.p[0], q.z - d.p[2]) < 1.8 && Math.abs(q.y - d.p[1]) < 2.5))) left.push(s); });
    // Best value for the detour first; what lies together counts as one
    const room = Math.max(100, made.total * .2), list = []; let extra = 0;
    while (left.length && list.length < 10) {
      let best = null; for (const s of left) { const g = left.filter(o => Math.abs(o.l.p[1] - s.l.p[1]) < 1.5 && Math.hypot(o.l.p[0] - s.l.p[0], o.l.p[2] - s.l.p[2]) < 4), v = g.reduce((n, o) => n + o.v, 0), score = v / (2 * s.len + 10); if (v >= least && extra + 2 * s.len <= room && (!best || score > best.score)) best = { s, g, score }; }
      if (!best) break; const { s, g } = best, kinds = new Map(); for (const o of g) kinds.set(o.l.c, (kinds.get(o.l.c) || 0) + 1); extra += 2 * s.len; left = left.filter(o => !g.includes(o));
      const by = [...kinds].sort((a, b) => worth(b[0]) - worth(a[0])); list.push({ leg: s.leg, i: s.i, p: s.l.p, path: s.path, extra: 2 * s.len, n: g.length, pic: by[0][0], kinds: by.map(b => b[0]), ids: g.map(o => lootId(o.l)), text: by.map(([k, n]) => (n > 1 ? n + ' × ' : '') + LTK[k][0]).join(', ') });
    }
    made.loot = list.sort((a, b) => a.leg - b.leg || a.i - b.i); made.extra = extra;
  }
  async function newLoot() { const t = tour; await addLoot(t); if (tour === t) { drawTour(); drawRoute(); } }
  // The safer way to the next stop is another line, so the loot beside the fastest one does not belong to it
  const routeLoot = () => (tour?.loot || []).filter(x => x.leg || !safeWay);
  const flatWay = (a, b) => Math.hypot(a[0] - b[0], a[2] - b[2]);
  async function planTour() {
    const steps = planSteps(), here = me && [me.x, me.y ?? heightAt(me.x, me.z), me.z], leave = S.plan?.end?.q;
    // Without a route past quests, the way to an exit is worked out here too, which finds the loot beside it
    const only = !S?.plan && here && to?.exit ? S.exits.find(x => x.name === to.exit) : null;
    if (!steps.length && !only) { if (tour || tourBusy) { tour = null; tourBusy = false; tourKey = ''; drawTour(); } tourExit = ''; if (S?.plan) next(); return; }
    const all = steps.map(s => ({ ...s, name: stepOf(s.q, s.t)[0].name, spots: stepOf(s.q, s.t)[1].spots })), endStep = leave && all.find(s => s.q === leave && s.t === S.plan.end.t), stops = all.filter(s => s !== endStep);
    const chosen = S.exits.find(x => x.name === tourExit && !x.hostile), exits = only ? [only] : endStep ? endStep.spots.map(p => ({ name: endStep.name, note: '', p, q: endStep.q, t: endStep.t })) : chosen ? [chosen] : S.exits.filter(x => x.open);
    // The places of a step come closest first, which changes while you walk: sorted, they give the same key
    const key = JSON.stringify([here && here.map(Math.round), stops.map(s => [s.q, s.t, s.spots.map(String).sort()]).sort(), exits.map(x => [x.name, x.p]).sort()]); if (key === tourKey) return; tourKey = key; tourBusy = true; drawPlan();
    const stale = () => tourKey !== key; let made = null;
    try {
      if (!await loadGrid()) throw new Error('no walking data'); if (stale()) return;
      // Steps with many places: only the most promising ones are walked
      if (stops.length && stops.reduce((n, s) => n + s.spots.length, 0) > 24) {
        const near = bestOrder(here, stops.map(s => s.spots), exits.map(x => x.p), flatWay).order;
        near.forEach((o, i) => { const s = stops[o.s], a = near[i - 1]?.p || here || o.p, b = near[i + 1]?.p || o.p; s.spots = [o.p, ...s.spots.filter(p => p !== o.p).sort((x, y) => flatWay(a, x) + flatWay(x, b) - flatWay(a, y) - flatWay(y, b)).slice(0, 2)]; });
      }
      const node = new Map(), at = p => { let k = node.get(p); if (k === undefined) node.set(p, k = joined(p)); return k; }, froms = [...(here ? [here] : []), ...stops.flatMap(s => s.spots)] /* you first: a new position is then the only one to walk from */, tos = [...new Set([...froms, ...exits.map(x => x.p)].map(at))].filter(k => k >= 0);
      for (const k of new Set(froms.map(at))) if (k >= 0 && !tos.every(t => t === k || way(k, t))) { await walk(k, tos); if (stale()) return; }
      const cost = (a, b) => { const x = at(a), y = at(b); return x === y ? flatWay(a, b) : way(x, y)?.cost ?? 1e5 + flatWay(a, b); };
      let got; if (stops.length) got = bestOrder(here, stops.map(s => s.spots), exits.map(x => x.p), cost);
      else { got = { order: [], end: -1 }; let c = Infinity; exits.forEach((x, i) => { const d = here ? cost(here, x.p) : 0; if (d < c) { c = d; got.end = i; } }); }
      const list = []; let from = here, total = 0;
      const leg = p => { const w = from && way(at(from), at(p)), same = from && at(from) === at(p), m = !from ? -1 : same ? flatWay(from, p) : w ? w.len : flatWay(from, p); total += Math.max(0, m); const r = { p, leg: m, nodes: w && !same ? [...w.path] : null, path: w && !same ? [...w.path].map(nodeAt) : from && m > 3 ? [from, p].map(q => new THREE.Vector3(q[0], q[1] + .5, q[2])) : null }; from = p; return r; };
      for (const o of got.order) list.push({ q: stops[o.s].q, t: stops[o.s].t, name: stops[o.s].name, ...leg(o.p) });
      const x = exits[got.end]; made = { key, stops: list, end: x ? { name: x.name, note: x.note, q: x.q, t: x.t, ...leg(x.p) } : null, total, foot: true, here };
    } catch (e) { console.warn('route past several quests', e); }
    if (stale()) return; passLoot(tour, here); tourBusy = false; tourBad = !made; tour = made; drawTour(); planLead = ''; followPlan(); drawPlan(); if (made) newLoot();
  }
  // What the panels show: worked out on the walking data, or the overlay's own order when there is none
  const plan = () => !S?.plan ? null : tour || (tourBad ? S.plan : null);
  function drawPlan() { drawQuests(); drawRoute(); drawGo(); }
  // His lines are metres wide, which hides doors close by. This draws every line about 10 pixels wide, near and far
  const wideLine = ribbon, thin = { value: 1 };
  ribbon = (pts, color, w, lift) => {
    const grp = wideLine(pts, color, w, lift), g = grp.children[0].geometry, at = g.attributes.position.array, side = new Float32Array(at.length);
    pts.forEach((p, i) => { for (const k of [6 * i, 6 * i + 3]) { side[k] = at[k] - p.x; side[k + 2] = at[k + 2] - p.z; } }); g.setAttribute('side', new THREE.BufferAttribute(side, 3));
    for (const m of grp.children) {
      m.onBeforeRender = (r, s, cam) => { thin.value = 2 * Math.tan(cam.fov * Math.PI / 360) / innerHeight * 5 / 1.7; };
      m.material.onBeforeCompile = s => { s.uniforms.thin = thin; s.vertexShader = 'attribute vec3 side;uniform float thin;\n' + s.vertexShader.replace('#include <begin_vertex>', 'vec3 transformed=position-side;transformed+=side*clamp(-(modelViewMatrix*vec4(transformed,1.)).z*thin,.03,2.2);'); };
    }
    return grp;
  };
  // A line, with the parts above the floor you look at laid just under its ceiling, as he does it
  function oneLine() {
    // One way at a time: his fastest or his safer line. On a route of several stops the overlay draws the fastest way to the next stop itself
    const own = !!tour && !!(to?.stop || to?.exit) && !!(tour.stops[0] || tour.end)?.path; $('rFast').classList.toggle('on', !safeWay && !own); $('rSafe').classList.toggle('on', safeWay); showR(); window.__wake?.(5);
  }
  function layLine(pts, color, wide = 1, lift = .42) {
    const cut = window.__floorCut; let run = [], up = false; const end = () => { if (run.length > 1) tourGrp.add(up ? ribbon(run.map(v => new THREE.Vector3(v.x, cut - .6, v.z)), new THREE.Color(color).lerp(new THREE.Color(0xffffff), .3), wide * .85, 0) : ribbon(run, color, wide, lift)); };
    for (const v of pts) { const u = cut != null && v.y > cut - .2; if (run.length && u !== up) { run.push(v); end(); run = [v]; } else run.push(v); up = u; } end();
  }
  function drawTour() {
    tourGrp.traverse(o => o.geometry?.dispose()); tourGrp.clear(); dropMarks(tourTags);
    if (tour) {
      const all = [...tour.stops, ...(tour.end ? [tour.end] : [])];
      // One line from you to the way out. The part to walk now is brighter and lies on top of later parts that use the same path
      all.forEach((s, i) => { if (s.path && (i || !safeWay)) layLine(s.path, i ? 0xffb300 : 0xffe94d, i ? 1.3 : 1.7, i ? .4 : .6); });
      for (const x of routeLoot()) {
        if (x.path.length > 1) layLine(x.path, x.leg ? 0xffb300 : 0xffe94d, .8, x.leg ? .4 : .6);
        addMark('ovloot', '', x.p, x.text, '', '', 'ovl', true, 'On your route: ' + x.text + (x.extra > 3 ? ' (' + Math.round(x.extra) + ' m extra)' : '')); const m = mk[mk.length - 1], ic = m.d.querySelector('.ic'); ic.innerHTML = lootSvg(x.pic); if (x.n > 1) ic.append(el('b', '', x.n)); tourTags.push(m); x.mark = m; layerOn.ovloot = true;
      }
      if (tour.end) { addMark('ovout', '', tour.end.p, 'Out: ' + tour.end.name, '⚑', '#4da3ff', '', false, 'Your route ends here'); tourTags.push(mk[mk.length - 1]); layerOn.ovout = true; }
    }
    numberMarks(); oneLine(); window.__wake?.(10);
  }
  const same = (a, b) => a && b && Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]) < .5;
  function numberMarks() {
    const st = tour ? tour.stops : [];
    for (const m of marks) {
      const i = st.findIndex(s => s.q === m.sub && s.t === m.step && same(s.p, m.p)); let a = i, b = i;
      if (i >= 0) { while (a > 0 && flatWay(st[a - 1].p, m.p) < 4) a--; while (b < st.length - 1 && flatWay(st[b + 1].p, m.p) < 4) b++; }
      const ic = m.d.querySelector('.ic'); ic.textContent = i < 0 ? m.no : a === b ? i + 1 : a + 1 + '-' + (b + 1); m.d.classList.toggle('stop', i >= 0); m.d.classList.toggle('off', !!tour && i < 0);
    }
  }
  { const d = window.__r3draw; window.__r3draw = () => { d(); drawTour(); }; } // Another floor was chosen
  const inPlan = q => planSteps().some(s => s.q === q.id);
  const openSteps = q => q.steps.filter(s => s.spots.length && !ticked[tickKey(q, s)]).map(s => ({ q: q.id, t: s.text }));
  function setPlan(steps) { planLead = ''; send('plan', { steps }); if (!steps.length) { S.plan = null; clearWay(); drawPlan(); } }
  function togglePlan(q) {
    if (inPlan(q)) return setPlan(planSteps().filter(s => s.q !== q.id)); const add = openSteps(q); if (!add.length) return say('Every step of ' + q.name + ' with a place here is ticked off.');
    setPlan([...planSteps(), ...add]);
  }

  // Once the extract list of this raid was read, his marks for the exits you do not have go away. Transits and secret exits, which are not
  // on that list, stay, and so does a mark that fits none of the overlay's exits. An exit of yours that his map lacks gets a mark
  const ownExits = [], plain = s => s.toLowerCase().replace(/\(.*?\)| · .*/g, '').replace(/[^a-z0-9]/g, '');
  function drawExits() {
    dropMarks(ownExits); const known = S.exits.some(x => x.raid), l = S.exits.filter(x => x.kind !== 'transit'), d = (x, m) => Math.hypot(x.p[0] - m.v.x, x.p[2] - m.v.z), his = mk.filter(m => m.layer === 'exfil');
    for (const m of his) {
      m.kind ??= m.sub; m.exit ??= plain(m.d.querySelector('.nm').textContent); m.sub = m.kind; if (!known || m.kind === 'transit' || m.kind === 'secret') continue;
      const c = Math.min(...l.map(x => d(x, m))), named = l.filter(x => plain(x.name) === m.exit), yours = named.some(x => x.raid) || (c < 60 && l.some(x => x.raid && d(x, m) < c + 10));
      if (!yours && (named.length || c < 60)) m.sub = 'not yours';
    }
    if (known) for (const x of l) if (x.raid && !his.some(m => m.sub !== 'not yours' && (m.exit === plain(x.name) || d(x, m) < 60))) { const k = EXK[x.kind] || EXK.pmc; addMark('exfil', EXK[x.kind] ? x.kind : 'pmc', x.p, x.name, k[2], k[1], '', false, x.name + (x.note ? ' · ' + x.note : '')); ownExits.push(mk[mk.length - 1]); }
    window.__wake?.(6);
  }
  function nearestQuest() {
    let best = null; for (const q of S.quests) for (const s of q.steps) if (s.spots.length && !ticked[tickKey(q, s)]) { const d = s.d >= 0 ? s.d : me ? Math.hypot(near(s.spots)[0] - me.x, near(s.spots)[2] - me.z) : 0; if (!best || d < best.d) best = { q, s, d }; }
    return best;
  }
  function drawGo() {
    const on = !!to && !!me; go.hidden = !to; if (!to) { drawRoute(); return; }
    const d = $('rRes').hidden ? '' : $(safeWay ? 'rSafeD' : 'rFastD').textContent;
    go.replaceChildren(el('b', '', to.stop && me && to.p && flatWay([me.x, 0, me.z], to.p) < 4 ? 'Here' : d || (on ? '...' : '–')), el('div', '', el('small', '', to.stop && plan()?.stops.length ? 'Stop 1 of ' + plan().stops.length : to.kind), el('span', '', to.name)));
    if (to.q) go.append(btn('Done', 'b y s', done, 'This step is done')); go.append(btn('✕', 'x', () => { if (S.plan) setPlan([]); clearWay(); }, 'Clear the route')); drawRoute();
  }
  let goT = 0; const later = () => { clearTimeout(goT); goT = setTimeout(() => { if (to && !goal && exSel.value === '') { to = null; markTo(); } drawGo(); if (S) planTour(); }, 60); };
  new MutationObserver(later).observe($('rHint'), { childList: true, characterData: true, subtree: true }); new MutationObserver(later).observe($('rRes'), { attributes: true, childList: true, subtree: true, characterData: true });
  let openEx = new Set();
  const lootSw = () => sw('Loot along the route', () => detours, v => { detours = v; keep.set('ovDetour', v ? '1' : '0'); if (v) passed.clear(); newLoot(); }, 'Good loot at most ' + OFF + ' m off your route, so up to ' + OFF * 2 + ' m extra each. On the way to an exit also the other kinds you picked under Layers');
  const lootRows = leg => { const out = []; for (const x of routeLoot()) if (x.leg === leg) { const pic = el('i'); pic.innerHTML = lootSvg(x.pic); const e = el('div', 'onway', pic, el('span', '', x.text), el('b', 'gold', x.extra > 3 ? '+' + meters(x.extra) : 'on the way'), btn('✕', 'x', ev => { ev?.stopPropagation(); for (const id of x.ids) passed.add(id); newLoot(); }, 'Leave this out')); e.onclick = () => flyTo(x.p); out.push(e); } return out; };
  function exitRow(x) {
    const r = el('div', 'exit' + (to?.exit === x.name || plan()?.end?.name === x.name ? ' on' : ''), el('div', 'f', x.name, x.raid && el('span', 'tag g', 'this raid'), x.hostile && el('span', 'tag r', 'hostile'), x.note && el('small', '', x.note)), x.d >= 0 && el('b', '', meters(x.d)));
    r.onclick = () => { if (!S.plan) return toExit(x); if (S.plan.end?.q) return say('A quest on your route already decides where you leave.'); if (x.hostile) return say(x.name + ' is hostile to you.'); tourExit = tourExit === x.name ? '' : x.name; planTour(); say(tourExit ? 'Your route ends at ' + x.name + '. Click it again for the best exit.' : 'Your route ends at the best exit again.'); }; return r;
  }
  function drawRoute() {
    const R = sec.route; if (!S) return; const n = nearestQuest(), frag = [];
    frag.push(S.you ? el('p', 'dim', S.you.hand ? 'Marked by you ' : 'Pinned ', el('span', 'gold', S.you.at), '. ', n ? 'Nearest quest spot: ' + meters(n.d) : 'None of your quests has a place here.') : el('p', 'dim', me ? 'You marked your place yourself. A raid screenshot replaces it.' : 'Press your screenshot key in a raid, or click the middle mouse button on the map where you are. Distances and routes then start there.'));
    frag.push(el('div', 'duo', btn('Nearest quest', 'b y', () => { const b = nearestQuest(); if (!me) return say('Take a raid screenshot first, or click the middle mouse button where you are.'); if (b) { if (S.plan) setPlan([]); toQuest(b.q, b.s); } else say('None of your quests has a place here.'); }), btn('Way out', 'b', () => { const x = S.exits.find(e => e.best) || (me && S.exits.filter(e => e.kind === 'pmc' && !e.hostile && !e.skip).sort((a, b) => Math.hypot(a.p[0] - me.x, a.p[2] - me.z) - Math.hypot(b.p[0] - me.x, b.p[2] - me.z))[0]); if (!me) return say('Take a raid screenshot first, or click the middle mouse button where you are.'); if (x) { if (S.plan) setPlan([]); toExit(x); } })));
    if (S.you?.hand) frag.push(btn('Remove my marker', 'b', () => send('here', { map: S.map })));
    if (!S.you) frag.push(btn(me ? 'Move my marker' : 'Mark where I am', 'b', () => { $('rMark').click(); say('Click the spot on the map where you are.'); }));
    if (to) {
      frag.push(el('h3', '', 'To ' + to.name)); const shown = !$('rRes').hidden;
      if (shown) for (const [on, id, text] of [[false, 'rFast', 'Fastest '], [true, 'rSafe', 'Safer, along the edge ']]) { const r = el('div', 'line' + (on === safeWay ? ' on' : ''), el('span', '', text + $(id + 'D').textContent), el('span', '', on === safeWay ? 'shown' : '')); r.onclick = () => { safeWay = on; keep.set('ovSafe', on ? '1' : '0'); drawTour(); drawGo(); }; frag.push(r); }
      const t = wayInfo(); if (t && !(shown && t.startsWith('To '))) frag.push(el('p', 'dim', t)); if (!S.plan && to.exit && tour) { const l = lootRows(0); frag.push(lootSw(), ...l); if (l.length) frag.push(el('p', 'dim', 'Up to ' + meters(routeLoot().reduce((n, x) => n + x.extra, 0)) + ' extra for this loot.')); }
      if (!S.plan) frag.push(el('div', 'duo', btn('Clear route', 'b', clearWay)));
    }
    if (S.plan) {
      const p = plan(), n = new Set(planSteps().map(s => s.q)).size; frag.push(el('h3', '', 'Best route: ' + n + (n === 1 ? ' quest' : ' quests'))); if (tourBusy) frag.push(el('p', 'dim', 'Working out the best route...'));
      frag.push(lootSw()); const onWay = leg => frag.push(...lootRows(leg));
      if (p) {
        p.stops.forEach((s, i) => { onWay(i); const c = el('div', 'q open', el('div', 'h', el('span', 'no' + (i ? ' st' : ' red'), i + 1), el('div', 'row', el('div', 'f', el('div', 'nm', s.name), el('div', 'dim', s.t)), s.leg >= 0 && el('b', 'gold', meters(s.leg)))));
          c.querySelector('.row').style.flex = 1; if (s.p) c.onclick = () => flyTo(s.p); if (!i) { const d = el('div', 'duo', btn('Done', 'b s', done), btn('Skip', 'b s', () => next(s.q, s.t))); d.onclick = e => e.stopPropagation(); c.append(d); } frag.push(c); });
        onWay(p.stops.length); if (p.end) { const r = el('div', 'exit', el('div', 'f', 'Then out: ' + p.end.name, p.end.note && el('small', '', p.end.note)), p.end.leg >= 0 && el('b', '', meters(p.end.leg))); if (p.end.p) r.onclick = () => flyTo(p.end.p); frag.push(r); }
        frag.push(el('p', 'dim', 'About ' + meters(p.total) + (p.foot ? ' on foot' : ' in straight lines') + (routeLoot().length ? ', plus ' + meters(routeLoot().reduce((n, x) => n + x.extra, 0)) + ' for loot' : '') + (me ? '. ' : ' from the first stop. ') + 'Follow the line from stop to stop; the part to the next stop is the bright one.' + (me ? '' : ' After a raid screenshot the route starts where you are.')));
      }
      frag.push(el('div', 'duo', btn('Change quests', 'b', () => openQuests()), btn('Clear route', 'b', () => setPlan([]))));
    } else frag.push(el('h3', '', 'Best route'), el('p', 'dim', 'The shortest way past your quests, then out.'), el('div', 'duo', btn('Route all quests', 'b y', () => planAll()), btn('Pick quests', 'b', () => openQuests())));
    frag.push(el('h3', '', 'Exits'), el('p', 'dim', (S.you ? 'Closest first. ' : '') + (S.plan ? 'Click one to end your route there.' : 'Click one for the route.') + (S.exitsRead ? ' ' + S.exitsRead + ' exits of this raid read.' : '')));
    const raid = S.exits.filter(x => x.raid), rest = S.exits.filter(x => !x.raid); for (const x of raid) frag.push(exitRow(x));
    for (const [k, name] of [['pmc', raid.length ? 'Not in this raid' : ''], ['scav', 'Scav'], ['shared', 'Co-op'], ['transit', 'Transits']]) {
      const l = rest.filter(x => x.kind === k); if (!l.length) continue; if (!name) { for (const x of l) frag.push(exitRow(x)); continue; }
      const d = el('details', '', el('summary', '', name + ' (' + l.length + ')'), ...l.map(exitRow)); d.open = openEx.has(k); d.ontoggle = () => d.open ? openEx.add(k) : openEx.delete(k); frag.push(d);
    }
    const y = box('route').scrollTop; R.replaceChildren(...frag.filter(Boolean)); if (on('route')) box('route').scrollTop = y;
  }

  // ==================== quests ====================
  let marks = [], cards = new Map(); const openIds = new Set(); // Any number of quests can be open
  let ticked = {}; try { ticked = JSON.parse(keep.get('ovTicked', '{}')) || {}; } catch (e) { }
  const tickKey = (q, s) => S.profile + '|' + q.id + '|' + s.text, saveTicks = () => { keep.set('ovTicked', JSON.stringify(ticked)); if (atPack()) drawQuests(); if (D.allquests && on('allquests')) drawAllQuests(); };
  const near = spots => !me ? spots[0] : spots.reduce((a, b) => Math.hypot(b[0] - me.x, b[2] - me.z, (b[1] - (me.y ?? b[1])) * 2) < Math.hypot(a[0] - me.x, a[2] - me.z, (a[1] - (me.y ?? a[1])) * 2) ? b : a);
  const allOpen = () => S.quests.length > 0 && S.quests.every(q => openIds.has(q.id));
  function showOpen() {
    for (const [k, c] of cards) c.classList.toggle('open', openIds.has(k)); for (const m of marks) m.d.classList.toggle('sel', openIds.has(m.sub));
    const b = sec.quests.querySelector('.unfold'); if (b) b.textContent = allOpen() ? 'Close all' : 'Open all';
  }
  function untick(k, name) { delete ticked[k]; saveTicks(); drawQuests(); drawMarks(); drawPlan(); say(name + ': the step is open again.'); }
  function select(id, on) { if (on) openIds.add(id); else openIds.delete(id); showOpen(); }
  function showQuest(id) { if (!on('quests') || packing) openQuests(); select(id, true); cards.get(id)?.scrollIntoView({ block: 'nearest' }); }
  // The card at a mark you clicked, with a Done button for every step at that place: marks this close together cover each other
  let askMark = null;
  function ask(m) {
    const was = askMark; if (was) { was.d.classList.remove('asks'); was.d.querySelector('.ovAsk')?.remove(); } askMark = null; if (!m || was === m) return;
    const c = el('div', 'ovAsk'), seen = new Set(), here = [m, ...marks.filter(o => o !== m && flatWay(o.p, m.p) < 4 && Math.abs(o.p[1] - m.p[1]) < 3)]; c.title = ''; c.onclick = e => e.stopPropagation();
    for (const o of here) {
      const [q, s] = stepOf(o.sub, o.step) || []; if (!s || seen.has(q.id + s.text)) continue; seen.add(q.id + s.text); const n = stopNo(q, s);
      c.append(el('div', '', el('b', '', (n > 0 ? 'Stop ' + n + ': ' : '') + q.name), el('small', '', s.text), btn('Done', 'y', () => doneStep(q, s), 'This step is done: takes it off the map and your route'), btn('Details', '', () => { ask(null); showQuest(q.id); }), seen.size === 1 && btn('Close', '', () => ask(null))));
    }
    askMark = m; m.d.classList.add('asks'); m.d.append(c);
    // Clear of the panel, the legend and the buttons at the bottom
    const r = m.d.getBoundingClientRect(), x = (r.left + r.right) / 2, h = c.offsetHeight + 12, up = r.bottom + h > innerHeight - 115 && r.top > h, w = 135 + 8, key = $('ovKey').getBoundingClientRect(), edge = i => $(i).getBoundingClientRect().right;
    const low = up ? r.top : r.bottom + h, left = w + Math.max(edge('ovBar'), edge('ovPane'), key.height && low > key.top ? key.right : 0);
    c.classList.toggle('up', up); c.style.marginLeft = Math.max(left - x, Math.min(0, innerWidth - w - x)) - 135 + 'px';
  }
  // The next stop goes on as with its own Done button. Any other step just leaves the route, and you stay where you are on the map
  function doneStep(q, s) {
    const k = tickKey(q, s); ask(null); if (to?.q === q.id && to.t === s.text) return doneKey(); if (ticked[k]) return;
    const plan = S.plan && planSteps(), planned = plan && plan.some(x => x.q === q.id && x.t === s.text); ticked[k] = Date.now(); saveTicks(); if (planned) next(q.id, s.text); drawQuests(); drawMarks();
    say('Done: ' + q.name, 'Undo', () => { delete ticked[k]; saveTicks(); if (planned) setPlan(plan); drawQuests(); drawMarks(); });
  }
  function drawMarks() {
    const back = askMark && [askMark.sub, askMark.step, askMark.p]; askMark = null;
    dropMarks(marks);
    S.quests.forEach((q, n) => q.steps.forEach(s => {
      if (ticked[tickKey(q, s)]) return;
      for (const p of s.spots) {
        addMark('ovq', q.id, p, q.name, String(n + 1), '', 'ovq', true, q.name + ': ' + s.text);
        const m = mk[mk.length - 1]; m.step = s.text; m.p = p; m.no = n + 1; m.d.classList.add('ovm'); m.d.onclick = () => { if (on('quests') && !packing) showQuest(q.id); ask(m); }; marks.push(m);
      }
    }));
    layerOn.ovq = questsOn; showOpen(); markTo(); numberMarks(); const again = back && marks.find(m => m.sub === back[0] && m.step === back[1] && same(m.p, back[2])); if (again) ask(again); window.__wake?.(6);
  }
  function finish(q) { if (inPlan(q)) setPlan(planSteps().filter(s => s.q !== q.id)); else if (to?.q === q.id) clearWay(); send('done', { id: q.id }); say(q.name + ' marked done.', 'Undo', () => send('active', { id: q.id })); }
  const stopNo = (q, s) => (plan()?.stops.findIndex(x => x.q === q.id && x.t === s.text) ?? -1) + 1;
  function drawQuests() {
    const Q = sec.quests, y = box('quests').scrollTop, frag = [who(), segs([[true, 'Before raid'], [false, 'In raid']], packing, turnQuests, 'grey')]; cards = new Map(); if (packing) { Q.replaceChildren(...frag, ...packList()); if (on('quests')) box('quests').scrollTop = y; return; }
    frag.push(el('h3', '', 'Active on ' + S.mapName)); if (!S.quests.length) frag.push(el('p', 'dim', 'No active quests here. Quests you accept or finish in Tarkov show up by themselves.'));
    if (S.plan) { const p = plan(); frag.push(el('div', 'way', el('b', '', 'Best route'), el('div', '', tourBusy || !p ? 'Working it out...' : p.stops.length + (p.stops.length === 1 ? ' stop' : ' stops') + (p.end ? ', then out at ' + p.end.name : '') + '. About ' + meters(p.total) + '.'), p?.end?.note && el('div', 'warn', p.end.name + ': ' + p.end.note), el('div', 'duo', btn('Show stops', 'b s', () => open('route')), btn('Clear route', 'b s', () => setPlan([]))))); }
    else if (S.quests.some(q => openSteps(q).length)) frag.push(el('p', 'dim', 'Tick the quests for this raid: the map shows the best route past all of them, then out.'));
    if (S.quests.length > 1) { const b = btn('Open all', 'b s unfold', () => { const all = allOpen(); for (const q of S.quests) if (all) openIds.delete(q.id); else openIds.add(q.id); showOpen(); }); b.style.marginBottom = '8px'; frag.push(b); }
    S.quests.forEach((q, n) => {
      const placed = q.steps.some(s => s.spots.length), planned = inPlan(q), d = q.steps.reduce((a, s) => s.d >= 0 && !ticked[tickKey(q, s)] ? Math.min(a, s.d) : a, 1e9);
      const c = el('div', 'q' + (planned ? ' pick' : ''), el('div', 'h', el('span', 'no' + (placed ? '' : ' any'), placed ? n + 1 : ''), el('div', '', el('div', 'nm', q.name), el('div', 'dim', q.trader), el('div', 'dim s1', q.steps[0]?.text), d < 1e9 && el('div', 'away', 'about ' + d + ' m away'))));
      if (placed) { const r = el('div', 'row' + (planned ? ' green' : ' dim'), btn('✓', 'ck' + (planned ? ' on' : ''), () => togglePlan(q)), 'Do this one this raid'); r.style.marginTop = '8px'; r.title = 'Puts it on your route'; r.onclick = e => { e.stopPropagation(); togglePlan(q); }; c.append(r); }
      const st = el('div', 'st', el('div', 'row', btn('Wiki', 'b s', () => send('wiki', { id: q.id }), 'Opens in your browser'), btn('Quest done', 'b s', () => finish(q), 'Tarkov tells it by itself when you hand a quest in; this is for when it did not')));
      st.firstChild.style.marginBottom = '9px';
      for (const s of q.steps) {
        const k = tickKey(q, s), r = el('div', 'step' + (ticked[k] ? ' ok' : ''), btn('✓', 'ck' + (ticked[k] ? ' on' : ''), () => { if (ticked[k]) delete ticked[k]; else ticked[k] = Date.now(); saveTicks(); if (S.plan && ticked[k] && S.plan.stops.concat(S.plan.end?.q ? S.plan.end : []).some(x => x.q === q.id && x.t === s.text)) setPlan(planSteps()); drawMarks(); drawPlan(); }, 'Done with this step: hides its marks'), el('div', 'tx', stopNo(q, s) > 0 && el('span', 'stp', 'Stop ' + stopNo(q, s)), s.text, s.needs.length > 0 && el('span', 'nd', 'Bring: ' + s.needs.join(', '))));
        if (s.spots.length) { const b = el('div'); b.style.cssText = 'display:flex;flex-direction:column;gap:5px'; b.append(btn('Show', 'b s', () => flyTo(near(s.spots))), btn('Route', 'b s', () => { if (S.plan) setPlan([]); toQuest(q, s); }, 'Only the way to this place. Tick the quest for one route past everything')); r.append(b); }
        st.append(r);
      }
      c.append(st); c.firstChild.onclick = () => select(q.id, !openIds.has(q.id)); frag.push(c); cards.set(q.id, c);
    });
    Q.replaceChildren(...frag); showOpen(); if (on('quests')) box('quests').scrollTop = y;
  }
  function drawMaps() {
    const M = sec.maps; M.replaceChildren(el('p', 'dim', 'Last played: ' + ({ regular: 'PvP', pve: 'PvE', pvpseason: 'Seasonal' }[S.played] || S.played) + '. Switches by itself.'));
    for (const m of S.maps) { const img = el(m.has ? 'img' : 'i'); if (m.has) { img.alt = ''; img.src = new URL(up + 'overlay-pictures/' + m.id + '.jpg', location.href).href; } const r = el('div', 'map' + (m.id === S.map ? ' on' : ''), img, el('span', '', m.name), !m.has && el('small', '', '2D map'), el('b', '', m.count || '')); r.onclick = () => send('map', { id: m.id }); M.append(r); }
  }

  // ==================== items ====================
  let itKind = keep.get('ovItems', 'all'), itShow = 'all', itOpen = '', itText = '', prices = null; const itList = el('div'), itHead = el('div'), itPrices = el('div'), itIn = el('input', 'in'), itSel = el('select', 'in');
  itIn.placeholder = 'Search'; for (const [v, t] of [['all', 'Everything'], ['find', 'Still to find'], ['ready', 'Ready'], ['fir', 'Found in raid']]) { const o = el('option', '', t); o.value = v; itSel.append(o); }
  itSel.onchange = () => { itShow = itSel.value; drawItems(); }; let priceT = 0; itIn.oninput = () => { itText = itIn.value.trim(); prices = null; clearTimeout(priceT); if (itText.length > 1) priceT = setTimeout(() => send('price', { id: itText }), 180); drawItems(); };
  const itBar = el('div', 'duo', itSel, itIn); sec.items.append(itHead, itBar, itPrices, itList);
  function itemRow(r) {
    const full = r.have >= r.total, why = r.isKey ? 'Opens a door for quests' : [r.quests && r.hideout ? r.quests.toLocaleString() + ' for quests, ' + r.hideout.toLocaleString() + ' for the hideout' : r.quests ? 'For quests' : 'For the hideout', r.fir && 'Found in raid'].filter(Boolean).join('. ');
    const set = n => send('have', { id: r.key, n: Math.max(0, Math.min(r.total, n)) });
    const f = el('div', 'f', el('div', 'nm', r.name), el('div', 'dim', why)); f.firstChild.onclick = () => { itOpen = itOpen === r.key ? '' : r.key; drawItems(); };
    if (r.money) f.append(el('div', 'gold', Math.min(r.have, r.total).toLocaleString() + ' of ' + r.total.toLocaleString()));
    else if (r.total > 1) { const i = el('input', 'in'); i.value = r.have; i.onchange = () => set(parseInt(i.value) || 0); f.append(el('div', 'cnt', btn('−', 'b', () => set(r.have - 1)), i, 'of ' + r.total.toLocaleString(), btn('+', 'b', () => set(r.have + 1)))); }
    const out = [el('div', 'it' + (full ? ' full' : ''), pic(r.icon, r.name), f, !r.money && btn('✓', 'ck big' + (full ? ' on' : ''), () => set(full ? 0 : r.total), full ? 'You have it. Click to clear' : 'I have it'))];
    if (itOpen === r.key) {
      const w = el('div', 'whys'); for (const x of r.what.slice().sort((a, b) => b.active - a.active)) w.append(el('div', '', el('b', 'gold', x.n.toLocaleString() + ' '), x.name + (x.who && x.who !== 'hideout' ? ', ' + x.who : '') + (x.fir ? ', found in raid' : ''), x.active && el('span', 'tag', x.who === 'hideout' ? 'next' : 'active')));
      if (!r.name.startsWith('Any: ')) w.append(el('div', 'duo', r.isKey ? btn('Show the door', 'b s', () => findKey(r.name)) : btn('Find on the map', 'b s', () => find(r.name)))); out.push(w);
    }
    return out;
  }
  function drawItems() {
    const I = D.items; itHead.replaceChildren(who(), segs([['all', 'All'], ['quests', 'Quests'], ['hideout', 'Hideout'], ['keys', 'Keys']], itKind, k => { itKind = k; keep.set('ovItems', k); drawItems(); }, 'grey'));
    const y = box('items').scrollTop, frag = []; if (!I) return itList.replaceChildren(el('p', 'dim', 'Loading...'));
    const q = itText.toLowerCase(), list = I.rows.filter(r => (itKind === 'all' || (itKind === 'keys' ? r.isKey : itKind === 'quests' ? r.quests && !r.isKey : r.hideout)) && (!q || r.name.toLowerCase().includes(q)) && (itShow === 'all' || (itShow === 'fir' ? r.fir : itShow === 'ready' ? r.have >= r.total : r.have < r.total)));
    const ready = list.filter(r => r.have >= r.total).length; frag.push(el('p', 'dim', (list.length - ready) + ' items to find, ' + ready + ' ready'));
    if (I.loading && itKind !== 'quests') frag.push(el('p', 'dim', 'Loading the hideout...')); if (I.problem) frag.push(el('p', 'warn', I.problem));
    if (I.notSet && (itKind === 'all' || itKind === 'hideout')) { const w = el('p', 'warn', I.notSet + ' hideout stations have no level yet and count as not built. '); w.append(btn('Set my hideout', 'b s', () => open('hideout'))); frag.push(w); }
    for (const [now, name] of [[true, 'Needed now'], [false, 'Later']]) { const l = list.filter(r => r.now === now); if (l.length) frag.push(el('h3', '', name + ' (' + l.length + ')'), ...l.flatMap(itemRow)); }
    itList.replaceChildren(...frag);
    itPrices.replaceChildren(); if (prices && prices.q === itText && prices.rows.length) { itPrices.append(el('h3', '', 'Prices')); for (const p of prices.rows) { const f = el('div', 'f', el('div', 'nm', p.name), el('div', p.good ? 'gold' : '', p.flea), el('div', 'dim', p.trader + (p.slot ? ' · ' + p.slot : '')), p.keep > 0 && el('div', 'warn', 'Keep ' + p.keep.toLocaleString() + ' for quests')); if (!p.preset) f.firstChild.onclick = () => find(p.name); itPrices.append(el('div', 'it', pic(p.id, p.name), f)); } }
    if (on('items')) box('items').scrollTop = y;
  }

  // ==================== what to bring ====================
  // For one map, which need not be the one shown: everything to pack, then the quests one by one. Steps you ticked off need nothing any more, but stay in the list: after a death they have to be done again
  const oneOf = l => l.length < 3 ? l.join(' or ') : l[0] + ' or ' + (l.length - 1) + ' others';
  function packList() {
    const B = D.bring; if (!B) return [el('p', 'dim', 'Loading...')];
    const maps = el('div', 'maps2'), frag = [el('p', 'dim', 'Which map are you going to?'), maps], pack = new Map(), cards = { true: [], false: [] };
    for (const m of S.maps) maps.append(btn(m.name + (m.count ? ' ' + m.count : ''), 'b s' + (m.id === B.map ? ' y' : ''), () => send('bringmap', { id: m.id }), m.count ? m.count + ' of your quests' : 'None of your quests'));
    for (const q of B.quests) {
      const steps = q.steps.filter(s => !ticked[tickKey(q, s)]), off = q.steps.filter(s => !steps.includes(s)), needs = steps.flatMap(s => s.needs); if (!q.here && !needs.length && !off.length) continue;
      const c = el('div', 'q open', el('div', 'nm', q.name), q.trader && el('div', 'dim', q.trader));
      for (const s of steps) if (s.needs.length) c.append(el('div', 'bstep', el('div', 'dim', s.text), ...s.needs.map(n => { const d = el('div', n.kind === 'quest' ? '' : 'gold', (n.n > 1 ? n.n + ' × ' : '') + oneOf(n.names) + (n.kind === 'quest' ? ' (quest item, pick it up first)' : '')); if (n.names.length > 2) d.title = n.names.join('\n'); return d; })));
      if (!steps.length) c.append(el('div', 'warn', 'You ticked everything off, but it is still active in Tarkov. Hand it in, or put a step back if you lost it.')); else if (!needs.length) c.append(el('div', 'dim', 'Nothing to bring')); cards[q.here].push(c);
      for (const s of off) { const r = el('div', 'step ok', el('div', 'tx', s.text), btn('Not done', 'b s', () => untick(tickKey(q, s), q.name), 'Puts this step back on the map')); r.style.marginTop = '8px'; c.append(r); }
      for (const n of needs) if (n.kind !== 'quest') { let p = pack.get(n.key); if (!p) pack.set(n.key, p = { ...n, n: 0, have: 0, quests: new Set() }); p.n = n.kind === 'item' ? p.n + n.n : 1; p.have = Math.max(p.have, n.have); p.quests.add(q.name); }
    }
    const order = ['key', 'item', 'weapon', 'part', 'gear', 'exit'], list = [...pack.values()].sort((a, b) => order.indexOf(a.kind) - order.indexOf(b.kind) || a.names[0].localeCompare(b.names[0])), n = cards.true.length;
    if (B.map !== S.map && S.maps.find(m => m.id === B.map)?.has) frag.push(el('div', 'duo', btn('Show ' + B.name + ' on the map', 'b s', () => send('map', { id: B.map }), 'It also opens by itself when you load in')));
    frag.push(el('h3', '', 'Pack for ' + B.name)); if (!list.length) frag.push(el('p', 'dim', n ? 'Your quests here need nothing special.' : 'None of your quests is on this map.'));
    for (const p of list) {
      const ok = p.have >= p.n, nm = el('div', 'nm', (p.n > 1 ? p.n + ' × ' : '') + oneOf(p.names)); if (p.names.length > 2) nm.title = p.names.join('\n');
      const state = !p.icon ? null : ok ? el('div', 'green', p.mine.length && p.names.length > 1 ? 'You have ' + oneOf(p.mine) : 'You have it') : p.have ? el('div', 'warn', 'You have ' + p.have + ' of ' + p.n) : B.stash ? el('div', 'warn', 'Not seen in your stash') : null;
      frag.push(el('div', 'it', p.icon && pic(p.icon, p.names[0]), el('div', 'f', nm, el('div', 'dim', 'For ' + [...p.quests].join(', ')), state)));
    }
    if (list.some(p => p.icon)) frag.push(el('p', 'dim', B.stash ? 'What you have comes from your stash screenshots and what you ticked under Items.' : 'Take screenshots of your stash and this list shows what you already have.'));
    if (n) frag.push(el('h3', '', 'Your quests here (' + n + ')'), ...cards.true); if (cards.false.length) frag.push(el('h3', '', 'Can be done on any map (' + cards.false.length + ')'), ...cards.false);
    return frag;
  }

  // ==================== find ====================
  const F = sec.find, elsewhere = el('div'), best = el('div'), keyNote = el('p', 'dim'); if ($('finder').firstChild.nodeType === 3) $('finder').firstChild.remove();
  F.append(el('h3', '', 'Find an item'), $('finder'), elsewhere, best, el('h3', '', 'Go to a key room'), $('rKeyBox'), keyNote); $('rKey').placeholder = 'Type a key or a room'; if ($('rKeyBox').hidden) keyNote.textContent = 'No locked doors are known on this map.';
  let searchT = 0; $('fIn').addEventListener('input', () => { best.replaceChildren(); elsewhere.replaceChildren(); clearTimeout(searchT); const q = $('fIn').value.trim(); if (q.length > 1) searchT = setTimeout(() => send('search', { id: q }), 250); });
  async function find(name) {
    if (!on('find')) open('find'); elsewhere.replaceChildren(); best.replaceChildren(); $('fSug').innerHTML = ''; clearTimeout(searchT); let n = 0; try { n = await window.__find(name); } catch (e) { }
    if (!n) { clearFind(); $('fIn').value = name; $('fRes').replaceChildren(el('p', 'dim', name + ' has no known place on ' + S.mapName + '.')); } send('find', { id: name });
  }
  $('fSug').addEventListener('click', () => setTimeout(() => { elsewhere.replaceChildren(); send('find', { id: $('fIn').value }); })); $('fRes').addEventListener('click', e => { if (e.target.id === 'fClear') best.replaceChildren(); });
  function drawFound(f) {
    if ($('fIn').value.toLowerCase() !== f.name.toLowerCase()) return; best.replaceChildren(el('h3', '', 'Best maps for it')); if (!f.maps.length) best.append(el('p', 'dim', 'It lies on no map. It may come from traders, bosses, crafts or quests.'));
    for (const m of f.maps) { const r = el('div', 'line' + (m.id === S.map ? ' on' : ''), el('span', '', m.name, el('span', 'dim', '  ' + m.places + (m.places === 1 ? ' place' : ' places'))), el('b', 'gold', m.per)); r.onclick = () => { if (m.id === S.map) return; keep.set('ovFind', f.name); send('map', { id: m.id }); }; best.append(r); }
  }
  function drawSearch(r) {
    if (r.q !== $('fIn').value.trim()) return; const here = new Set([...$('fSug').querySelectorAll('button')].map(b => b.children[0].textContent.toLowerCase())), more = r.rows.filter(x => !here.has(x.name.toLowerCase()));
    elsewhere.replaceChildren(); if (!more.length || here.size >= 8) return; elsewhere.append(el('p', 'dim', 'On other maps:')); for (const x of more) { const l = el('div', 'line', el('span', '', x.name)); l.onclick = () => find(x.name); elsewhere.append(l); }
  }
  function findKey(name) { open('find'); $('rKey').value = name; $('rKey').dispatchEvent(new Event('change')); }
  $('rKey').addEventListener('change', () => { const k = keyFind($('rKey').value); if (!k) { keyNote.textContent = 'No locked door on this map takes that key. Try part of the name, for example 314 or factory.'; return; } keyNote.textContent = me ? 'The way to the door is on the map.' : 'The door is marked. The way appears after a raid screenshot.'; if (S.plan) setPlan([]); to = { kind: 'Key', name: k }; markTo(); layerOn.goal = true; drawGo(); if (goal && !me) flyTo([goal.x, goal.y, goal.z]); });

  // ==================== wide pages ====================
  let laterAll = false; const laterOf = new Set(); let qText = '', qShow = 'active', stText = '';
  const top = (name, ...more) => el('div', 'head', el('h2', '', name), ...more, btn('✕', 'x', () => open(''), 'Close'));
  const fill = (...kids) => { const y = wide.scrollTop, f = document.activeElement?.dataset?.f; const pos = f && document.activeElement.selectionStart; wide.replaceChildren(...kids.filter(Boolean)); wide.scrollTop = y; if (f) { const i = wide.querySelector(`[data-f="${f}"]`); if (i) { i.focus(); i.setSelectionRange(pos, pos); } } };
  const field = (id, value, hint, set) => { const i = el('input', 'in'); i.dataset.f = id; i.value = value; i.placeholder = hint; i.style.maxWidth = '340px'; i.oninput = () => set(i.value); return i; };
  function drawHideout() {
    const H = D.hideout; if (H.problem) return fill(top('My hideout'), el('p', 'warn', H.problem)); if (!H.stations.length) return fill(top('My hideout'), el('p', 'dim', 'Loading the hideout...'));
    const cards = el('div', 'cards'); for (const s of H.stations) {
      const c = el('div', 'card' + (s.can ? ' can' : ''), el('h4', '', s.name), segs([...Array(s.max + 1).keys()].map(i => [i, i ? String(i) : 'None']), s.known ? s.level : -1, n => send('level', { id: s.id, n }))), [nx, ...rest] = s.levels;
      const items = l => { const w = el('div', 'needs'); for (const i of l.items) { const e = el('div', 'need' + (i.have >= i.count ? ' ok' : ''), pic(i.id, i.shortName), i.money || Math.min(i.have, i.count) + '/' + i.count); e.title = i.name + (i.fir ? '\nMust be found in raid' : '') + (i.money ? '' : '\nClick to find it on the map'); if (!i.money) e.onclick = () => find(i.name); w.append(e); } return w; };
      if (!nx) c.append(el('div', 'green', 'Fully built')); else c.append(el('div', s.can ? 'green' : 'dim', 'Next is level ' + nx.level + (nx.after ? ', after ' + nx.after : '') + '.' + (s.can ? ' You have all items.' : '')), items(nx));
      const show = laterAll || laterOf.has(s.id); if (rest.length && !laterAll) { const b = btn(show ? 'Hide later levels' : rest.length === 1 ? 'Later level (' + rest[0].level + ')' : 'Later levels (' + rest[0].level + ' to ' + rest[rest.length - 1].level + ')', 'b s', () => { laterOf.has(s.id) ? laterOf.delete(s.id) : laterOf.add(s.id); drawHideout(); }); b.style.cssText = 'display:block;width:100%;margin-top:10px'; c.append(b); }
      if (show) for (const l of rest) { const h = el('div', 'dim', 'Level ' + l.level + (l.after ? ', after ' + l.after : '') + '.'); h.style.marginTop = '10px'; c.append(h, items(l)); } cards.append(c);
    }
    const seg = who(); seg.style.cssText = 'width:270px;margin:0'; fill(top('My hideout', seg, btn(laterAll ? 'Hide later levels' : 'Show all later levels', 'b', () => { laterAll = !laterAll; laterOf.clear(); drawHideout(); })), el('div', 'dim', H.built + ' of ' + H.total + ' levels built. For the next levels: ' + H.missing + ' different items to find, ' + H.ready + ' ready. What you have comes from your stash screenshots and from what you tick under Items.'), H.notSet > 0 && el('div', 'warn', 'Click the level you have at each station, once. ' + H.notSet + ' not set yet.'), cards);
  }
  let sure = false;
  function drawStash() {
    const T = D.stash, act = (a, id, value) => send('stash', { act: a, id: id || '', value: value || '' }), seg = who(); seg.style.cssText = 'width:270px;margin:0';
    const head = top('My stash', seg, btn('Read recent screenshots', 'b', () => act('recent'), 'Reads the stash screenshots of the last two days again'), !T.empty && btn(sure ? 'Click again: empty the list' + (T.files ? ' and move ' + T.files + ' screenshots to the Recycle Bin' : '') : 'Delete all', 'b' + (sure ? ' bad' : ''), () => { if (sure) { sure = false; act('clear'); } else { sure = true; drawStash(); setTimeout(() => { if (sure) { sure = false; if (tab === 'stash') drawStash(); } }, 6000); } }, 'Nothing changes in Tarkov'));
    if (T.empty) return fill(head, el('p', '', 'Open your stash in Tarkov and press your screenshot key. Scroll down and take another one until you have seen all of it. An opened container is read too.'), T.note && el('p', T.bad ? 'warn' : 'dim', T.note)); if (T.loading) return fill(head, el('p', 'dim', 'Loading prices...'));
    const q = stText.trim().toLowerCase(), rows = T.rows.filter(r => !q || r.name.toLowerCase().includes(q)), ask = rows.filter(r => r.which.length || r.unsure), areas = segs(T.areas.map(a => [a.id, a.name]), T.area, id => act('area', id), 'grey'); areas.style.cssText = 'display:inline-flex;margin:0';
    const line = r => { const tags = el('div', 'dim'); if (r.fir) tags.append(el('span', r.quests || r.needed ? 'gold' : 'green', '✓ ' + r.fir.toLocaleString() + ' found in raid  ')); if (r.other) tags.append(r.other.toLocaleString() + ' not found in raid  '); if (r.quests || r.needed) tags.append(el('span', 'warn', 'Needed now' + (r.quests ? ': ' + r.quests : ''))); if (r.place) tags.append(' ' + r.place);
      const td = el('td', '', el('b', 'gold', r.n.toLocaleString() + '× '), el('b', '', r.name), tags);
      if (r.which.length) td.append(el('div', 'duo', 'Which one?', ...r.which.map(w => btn(w.name, 'b s', () => act('which', r.key, w.id))))); else if (r.unsure) td.append(el('div', 'duo', 'Does it have a checkmark?', btn('Yes', 'b s', () => act('fir', r.key, 'yes')), btn('No', 'b s', () => act('fir', r.key, 'no'))));
      for (const b of td.querySelectorAll('.duo .b')) b.style.flex = 'none'; const v = el('td', 'r', el('b', '', r.value ? r.value.toLocaleString() + ' ₽' : 'no price'), r.n > 1 && r.value > 0 && el('div', 'dim', r.each.toLocaleString() + ' ₽ each')); return el('tr', '', el('td', '', pic(r.icon, r.name)), td, v); };
    fill(head, el('div', 'row', el('h2', 'gold', 'about ' + T.worth.toLocaleString() + ' ₽'), el('span', '', T.count.toLocaleString() + ' items')), el('p', 'dim', T.about), T.note && el('p', T.bad ? 'warn' : 'dim', T.note), T.unread && el('p', 'warn', T.unread), el('div', 'row', field('stash', stText, 'Search your stash', v => { stText = v; drawStash(); }), areas, T.area.startsWith('box:') && btn('Forget this container', 'b s', () => act('forget'))),
      ask.length > 0 && el('h3', '', 'Please check'), ask.length > 0 && el('table', 'l', ...ask.map(line)), el('table', 'l', ...rows.filter(r => !ask.includes(r)).map(line)));
  }
  let forget = false; const when = t => { const d = new Date(t), days = Math.round((new Date().setHours(0, 0, 0, 0) - new Date(t).setHours(0, 0, 0, 0)) / 864e5); return (days < 1 ? 'today' : days < 2 ? 'yesterday' : d.toLocaleDateString([], { day: 'numeric', month: 'short' })) + ' at ' + d.toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' }); };
  function drawAllQuests() {
    const A = D.allquests, q = qText.trim().toLowerCase(), hit = r => !q || (r.name + ' ' + r.trader + ' ' + r.maps).toLowerCase().includes(q), recent = qShow === 'recent', newest = (a, b) => b.t - a.t;
    const rows = A.filter(r => hit(r) && (qShow === 'all' || r.status === (recent ? 'done' : qShow)) && (!recent || r.t)), seg = who(), kinds = segs([['active', 'Active'], ['open', 'Not started'], ['done', 'Finished'], ['recent', 'Recently done'], ['all', 'All']], qShow, k => { qShow = k; drawAllQuests(); }, 'grey'); seg.style.cssText = 'width:270px;margin:0'; kinds.style.cssText = 'width:500px;margin:0';
    if (recent || qShow === 'done') rows.sort(newest); if (recent) rows.length = Math.min(rows.length, 30);
    const line = r => { const s = segs([['open', 'Not started'], ['active', 'Active'], ['done', 'Finished']], r.status, k => k !== r.status && send(k, { id: r.id }), 'grey'); s.style.cssText = 'display:inline-flex;margin:0;min-width:270px'; return el('tr', '', Object.assign(el('td', '', el('b', '', r.name), el('div', 'dim', [r.trader, r.level > 1 && 'level ' + r.level, r.side, r.maps].filter(Boolean).join(' · ')), r.status === 'done' && r.t > 0 && el('div', 'gold', 'Finished ' + when(r.t * 1000) + (r.hand ? ', marked by you' : ''))), { colSpan: 2 }), el('td', 'r', s)); };
    // Steps you ticked off of quests that are not finished yet. The last one ticked comes first; ticks from before 4.8.4 have no time
    const steps = !recent ? [] : Object.keys(ticked).reverse().map(k => { const [who, id, ...t] = k.split('|'), r = who === S.profile && A.find(x => x.id === id); return r && r.status !== 'done' && hit(r) && { k, r, text: t.join('|'), t: ticked[k] }; }).filter(Boolean);
    const step = x => el('tr', '', Object.assign(el('td', '', el('b', '', x.r.name), el('div', '', x.text), el('div', 'gold', x.t > 1 ? 'Ticked off ' + when(x.t) : 'Ticked off')), { colSpan: 2 }), el('td', 'r', btn('Not done', 'b s', () => untick(x.k, x.r.name), 'Puts this step back on the map')));
    const other = q && !rows.length && !steps.length && qShow !== 'all' ? A.filter(hit).length : 0;
    fill(top('All quests', seg, btn(forget ? 'Click again to forget all progress' : 'Start over after a wipe', 'b' + (forget ? ' bad' : ''), () => { if (forget) { forget = false; send('forget'); } else { forget = true; setTimeout(() => { if (forget) { forget = false; if (tab === 'allquests') drawAllQuests(); } }, 6000); } drawAllQuests(); }, 'Forgets the quests and items marked for this character')), el('p', 'dim', 'Quests you accept or finish are read from Tarkov\'s logs. Correct one here when it is wrong. After a raid that went wrong, \'Recently done\' shows what you ticked off.'), el('div', 'row', field('quests', qText, 'Search a quest, trader or map', v => { qText = v; drawAllQuests(); }), kinds),
      recent && el('h3', '', 'Steps you ticked off'), recent && (steps.length ? el('table', 'l', ...steps.map(step)) : el('p', 'dim', 'None.')), recent && el('h3', '', 'Finished quests'),
      el('table', 'l', ...rows.slice(0, 250).map(line)), rows.length > 250 && el('p', 'dim', (rows.length - 250) + ' more. Type part of the name.'), !rows.length && el('p', 'dim', 'None.'), other > 0 && btn('Show ' + other + ' in all quests', 'b s', () => { qShow = 'all'; drawAllQuests(); }));
  }

  // ==================== settings ====================
  const hello = el('div'); hello.id = 'ovHello'; hello.hidden = true; document.body.append(hello);
  function drawSettings() {
    const T = D.settings, X = sec.settings, frag = [], y = box('settings').scrollTop; const groups = [['Prices', r => /price|slot|opacity/i.test(r.name) && r.kind !== 'tool'], ['Game', r => r.kind !== 'tool'], ['Tools', r => true]], left = new Set(T.rows);
    for (const [name, is] of groups) { const l = [...left].filter(is); l.forEach(r => left.delete(r)); frag.push(el('h3', '', name)); if (name === 'Game') { const m = sw('3D map', () => true, () => send('flat')); frag.push(m, el('div', 'dim', 'Off: the flat map')); }
      for (const r of l) {
        if (r.kind === 'switch') { const e = sw(r.name, () => r.value, () => send('set', { id: r.name, value: '' })); frag.push(e, r.about && el('div', 'dim', r.about)); }
        else if (r.kind === 'choice') frag.push(el('div', '', r.name), segs(r.options.map(o => [o, o]), r.value, v => send('set', { id: r.name, value: v })));
        else if (r.kind === 'key') frag.push(el('div', 'row', el('div', 'f', el('div', '', r.name), el('div', r.value ? 'gold' : 'dim', r.about)), btn(r.value ? 'Cancel' : 'Change', 'b s', () => send('set', { id: r.name, value: '' }))));
        else { const b = btn(r.name, 'b s', () => send('set', { id: r.name, value: '' }), r.about); b.style.margin = '0 6px 6px 0'; b.style.display = 'inline-block'; frag.push(b); }
      } }
    const g = btn('Getting started', 'b s', () => send('welcome')); g.style.display = 'inline-block'; frag.push(g); X.replaceChildren(...frag.filter(Boolean)); if (on('settings')) box('settings').scrollTop = y;
    hello.hidden = !T.welcome; if (T.welcome) { const k = T.rows.find(r => r.name === 'Screenshot key'), p = (t, a) => el('p', '', el('b', '', t), a); hello.replaceChildren(el('div', '', el('h2', '', 'Getting started'), p('1. Borderless', 'In Tarkov: Settings > Graphics > Screen Mode: Borderless.'), p('2. Put this window where you want it', 'On a second monitor if you have one. Drag it by the top edge.'), p('3. Your screenshot key', k?.about || ''), el('div', 'duo', btn(k?.value ? 'Cancel' : 'Change the key', 'b', () => send('set', { id: 'Screenshot key', value: '' })), btn('Got it', 'b y', () => send('welcomed'))), p('4. Press that key in a raid', 'The map shows where you are and which way you look. Outside a raid it reads your stash.'))); }
  }
  const onKey = e => { if (!D.settings?.waiting) return; e.preventDefault(); e.stopImmediatePropagation(); send('key', { id: e.code }); }, onKeyUp = e => { if (D.settings?.waiting && e.code === 'PrintScreen') send('key', { id: e.code }); };
  function listen(w) { w.addEventListener('keydown', onKey, true); w.addEventListener('keyup', onKeyUp, true); } // Twice the same does nothing
  listen(window);

  // ==================== your position ====================
  let you = null, last = null; const icon = youEl.querySelector('.ic'); youEl.classList.add('ovMe'); youEl.classList.remove('small'); if (youEl.querySelector('.nm')) youEl.querySelector('.nm').textContent = 'YOU';
  icon.innerHTML = '<svg viewBox="-27 -27 54 54"><path d="M0-26 9-10-9-10z" fill="#e8230f" stroke="#fff" stroke-width="2.500" stroke-linejoin="round"/><circle r="9" fill="#e8230f" stroke="#fff" stroke-width="3"/></svg>'; const svg = icon.firstChild;
  // The ground mesh runs under bridges, so follow the ray down to the first walkable level outdoors. Indoors the roof hides the floors, and the ground counts
  function deckAt(ray, ground) {
    const N = N3, o = ray.origin, d = ray.direction; if (!N || !FX.J || window.__floorCut != null || d.y > -.05) return null;
    const top = N.ylo + 16384 * N.bin, end = ground ? ground.distanceTo(o) - 1 : 3000; let s = Math.max(0, (o.y - top) / -d.y), y0 = o.y + d.y * s;
    for (; s < end; s += .4) {
      const x = o.x + d.x * s, y = o.y + d.y * s, z = o.z + d.z * s, c = Math.floor((x - N.x0) / N.cell), r = Math.floor((z - N.z0) / N.cell);
      if (c >= 0 && r >= 0 && c < N.nx && r < N.nz) for (let i = r * N.nx + c, k = N.off[i]; k < N.off[i + 1]; k++) { const h = n3y(k); if (N.main[k] && h <= y0 + .1 && h >= y - .1 && !roomAt(x, h, z)) return new THREE.Vector3(x, h, z); }
      y0 = y;
    }
    return null;
  }
  // A middle click puts you there; holding it and moving still zooms
  let midAt = null; const onMap = e => e.button === 1 && (e.target === canvas || $('poi').contains(e.target));
  addEventListener('pointerdown', e => { if (onMap(e)) loadNav3(); midAt = onMap(e) ? [e.clientX, e.clientY] : null; }, true);
  addEventListener('pointerup', async e => {
    const a = midAt; midAt = null; if (!a || !onMap(e) || Math.hypot(e.clientX - a[0], e.clientY - a[1]) > 5 || !S) return;
    if (FX.on) return say('Close the building first, then mark where you are.');
    const R = canvas.getBoundingClientRect(), rc = new THREE.Raycaster(); camera.updateMatrixWorld(); rc.setFromCamera(new THREE.Vector2((e.clientX - R.left) / R.width * 2 - 1, 1 - (e.clientY - R.top) / R.height * 2), camera);
    const ground = rc.intersectObjects(terrMeshes, false)[0]?.point, map = S.map; await loadNav3();
    // With a floor open, a click beside the building means the ground there
    let p = window.__floorPick?.(rc.ray), y; if (p) { const k = N3 ? n3snap(p.x, p.y, p.z, 8) : 0; if (N3 && (k < 0 || Math.abs(n3y(k) - p.y) > 3)) p = null; else y = pickY(p); }
    p ||= deckAt(rc.ray, ground) || ground; if (!p) return say('No ground there. Click on the map, and indoors open the floor you are on first.');
    send('here', { map, x: p.x, y: y ?? p.y, z: p.z });
  }, true);
  const A = new THREE.Vector3(), B = new THREE.Vector3();
  function turn() {
    requestAnimationFrame(turn); if (!you || you.hand || document.hidden) return;
    const r = you.yaw * Math.PI / 180; camera.updateMatrixWorld(); A.set(you.x, you.y, you.z).project(camera); B.set(you.x + Math.sin(r) * 2, you.y, you.z + Math.cos(r) * 2).project(camera); if (A.z > 1 || B.z > 1) return;
    const a = Math.atan2((B.x - A.x) * innerWidth, (B.y - A.y) * innerHeight) * 180 / Math.PI; if (Math.abs(a - (last ?? 999)) > .3) { last = a; svg.style.transform = `rotate(${a.toFixed(1)}deg)`; }
  }
  // The building and floor a place is in, or null when it is outside or on a roof
  function roomAt(x, y, z) {
    const J = FX.J; if (!J) return null; let best = null;
    const inside = (b, x, z) => { const c = Math.floor((x - b.bx) / J.cell), r = Math.floor((z - b.bz) / J.cell); return c >= 0 && r >= 0 && c < b.r[2] && r < b.r[3] && b.M[r * b.r[2] + c] === 1; };
    for (const b of J.b) if (y > b.lev[0] - 1.5 && y < b.cut[b.cut.length - 1] + .5 && inside(b, x, z) && (!best || b.area < best.area)) best = b;
    if (!best) return null; let i = 0; best.lev.forEach((l, k) => { if (l <= y + .9) i = k; }); return { b: best, i };
  }
  // His floor buttons know one building per map. This lets the same view open any floor of any building
  if (!FLOORS.length) FLOORS.push({ name: '' }); // His building view needs the first floor of the list, also on maps without floors
  const floorOf = FX.floorOf; FX.floorOf = f => f?.room || floorOf(f);
  let looking = null; const roofBtn = btn('Close the building', '', () => lookOut()); roofBtn.hidden = true; floors.prepend(roofBtn);
  function lookOut() { looking = null; roofBtn.hidden = true; if (FLOORS.length > 1) setFloor(data.floorStart || 0); else FX.floor(null); window.__wake?.(10); }
  // Opens the building around a place on the right floor, so that you see the room and not the roof. False when the place is outside
  function lookIn(p) {
    const w = roomAt(p[0], p[1], p[2]); if (!w) { if (looking || (window.__floorIdx && !data.floorStart)) lookOut(); floorFor({ x: p[0], y: p[1], z: p[2] }); return (window.__floorIdx || 0) > 0; }
    const k = FLOORS.findIndex(f => { const q = floorOf(f); return q && q.b === w.b && q.i === w.i; });
    if (k >= 0) { looking = null; roofBtn.hidden = true; if (window.__floorIdx !== k) setFloor(k); return true; }
    if (window.__floorIdx && !data.floorStart) setFloor(0);
    looking = w; roofBtn.hidden = false; FX.floor({ name: '', room: w }); return true;
  }
  const flyOver = flyTo;
  flyTo = p => { // Also what his item list and key rooms use
    let inside = false; try { inside = lookIn(p); } catch (e) { }
    if (!inside) return flyOver(p); exitWalk(); controls.target.set(p[0], p[1], p[2]); camera.position.set(p[0] + 14, p[1] + 30, p[2] + 20); controls.update(); window.__wake?.(20);
  };
  function floorFor(p) {
    if (typeof FLOORS === 'undefined' || FLOORS.length < 2) return; const under = heightAt(p.x, p.z) - p.y > 3; if (!data.floorStart && !under) { if (window.__floorIdx) setFloor(0); return; }
    for (let i = 0; i < FLOORS.length; i++) { const f = FLOORS[i], hi = f.cut ?? 1e9, low = FLOORS[i + 1]?.cut ?? -1e9, a = f.area; if (f.hide || p.y >= hi || p.y < low || (a && !(p.x > a[0] && p.x < a[2] && p.z > a[1] && p.z < a[3]))) continue; if (window.__floorIdx !== i) setFloor(i); return; }
  }
  function place(p) {
    const fresh = !you || you.t !== p.t; you = p; last = null; svg.firstChild.style.display = p.hand ? 'none' : ''; if (!fresh) return; if (p.hand) { setMe(p.x, p.z, p.y); window.__wake?.(20); return; } try { lookIn([p.x, p.y, p.z]); } catch (e) { }
    setMe(p.x, p.z, p.y); exitWalk(); const r = p.yaw * Math.PI / 180;
    controls.target.set(p.x + Math.sin(r) * 12, p.y, p.z + Math.cos(r) * 12); camera.position.set(p.x - Math.sin(r) * 45, p.y + 55, p.z - Math.cos(r) * 45); controls.update(); window.__wake?.(20);
  }

  // ==================== legend ====================
  // Only what is in view right now
  const legend = el('div'), legendRows = el('div'); legend.id = 'ovKey'; legend.hidden = true; legend.classList.toggle('shut', keep.get('ovKey', '1') === '0'); let legendNow = '';
  legend.append(btn('Legend', '', () => { const shut = legend.classList.toggle('shut'); keep.set('ovKey', shut ? '0' : '1'); }, 'Fold or unfold'), legendRows); document.body.append(legend);
  // The same pictures on the buttons that pick the kinds
  function lootButtons() {
    const list = [...$('sLoot').querySelectorAll('button .key:not(.pc)')]; if (!list.length) return; const names = Object.keys(LTK).filter(k => LOOT_PIC[k]).sort((a, b) => LTK[b][0].length - LTK[a][0].length);
    for (const s of list) { const k = names.find(k => s.parentNode.textContent.startsWith(LTK[k][0] + ' ')); s.classList.add('pc'); if (!k) continue; s.style.background = 'none'; s.innerHTML = lootSvg(k); const b = s.parentNode; kindButtons.set(k, b);
      if (k in lootPicks && !!lootPicks[k] !== LOOT_ON.has(k)) b.click();
      b.addEventListener('click', () => { lootPicks[k] = LOOT_ON.has(k) ? 1 : 0; keep.set('ovLoot', JSON.stringify(lootPicks)); showPicks(); if (tour && !tour.stops.length) { clearTimeout(pickT); pickT = setTimeout(newLoot, 300); } });
    }
    showPicks();
  }
  function drawLegend() {
    if (document.hidden || !S) return; seenFrom = legend.offsetLeft - 14; const rows = [], add = (color, text, sign = '', cls = '', pic = '') => rows.push([color, text, sign, cls, pic]), seen = (layer, sub) => layerOn[layer] && mk.some(m => m.layer === layer && m.shown && (sub === undefined || m.sub === sub));
    if (me) add('#e8230f', 'You', '', 'rd');
    const first = safeWay ? '#38d39f' : '#ffe94d', way = tour && !tour.stops.length ? (safeWay ? 'Safer way out' : 'Way out') : safeWay ? 'Safer way to the next stop' : 'Way to the next stop';
    if (tour) { if ((to?.stop || to?.exit) && me) add(first, way, tour.stops.length ? '1' : '', 'ln'); if (tour.stops.length) add('#ffb300', me ? 'Way after that' : 'Your route', me ? '2' : '1', 'ln'); }
    else if (to && me && !$('rRes').hidden) add(safeWay ? '#38d39f' : '#ff3b30', safeWay ? 'Safer way' : 'Fastest way', '', 'ln');
    if (layerOn.ovq && marks.some(m => m.shown && !m.d.classList.contains('stop'))) add('#ffd43b', 'Quest place', '1');
    const outs = layerOn.exfil ? Object.keys(EXK).filter(k => EX_ON.has(k) && seen('exfil', k)).map(k => [EXK[k][1], k === 'transit' ? 'Transit' : EXK[k][0], EXK[k][2]]) : []; if (outs.length) rows.push(['', outs, '', 'outs', '']);
    if (seen('ovz')) add('#d3382c', 'Mines and sniper zones', '!'); if (seen('ovu')) add('#5b8def', 'UN soldiers', 'U');
    const kinds = new Set(layerOn.loot || nearNow || (nearOn && me) ? lootSeen : []); for (const x of routeLoot()) if (x.mark?.shown) for (const k of x.kinds) kinds.add(k);
    for (const k in LTK) if (kinds.has(k)) add(LTK[k][1], LTK[k][0], LTK[k][2], '', LOOT_PIC[k] ? k : '');
    lootButtons();
    legend.hidden = !rows.length || !!window.__fx?.on; const now = JSON.stringify(rows); if (now === legendNow) return; legendNow = now;
    legendRows.replaceChildren(...rows.map(([color, text, sign, cls, pic]) => { if (cls === 'outs') return el('p', 'outs', ...text.map(([c, name, s]) => { const i = el('i', 'rd', s); i.style.background = c; return el('span', '', i, name); })); const i = el('i', pic ? 'pc' : cls, pic ? '' : sign); if (pic) { i.innerHTML = lootSvg(pic); return el('p', '', i, text); } i.style.background = color; if (color === '#e8230f' || color === '#d3382c') i.style.color = '#fff'; return el('p', '', i, text); }));
  }
  setInterval(drawLegend, 400);

  // ==================== news from the overlay ====================
  const draw = { items: drawItems, hideout: drawHideout, stash: drawStash, allquests: drawAllQuests, settings: drawSettings }; const shown = {};
  const changed = (k, v) => { const j = JSON.stringify(v); if (shown[k] === j) return false; shown[k] = j; return true; };
  function apply({ kind, data: d }) {
    if (kind === 'popclosed') return dock(d, true); if (kind === 'donekey') return doneKey();
    if (kind === 'main') {
      const turned = !S || S.raid !== d.raid; if (S && turned) passed.clear(); S = d; if (turned) turnQuests(!d.raid); const sk = 'ovSince|' + S.profile, was = keep.get(sk, ''); if (was !== String(S.since)) { if (was) { for (const k in ticked) if (k.startsWith(S.profile + '|')) delete ticked[k]; saveTicks(); } keep.set(sk, String(S.since)); }
      logo.replaceChildren(el('b', '', '3D'), S.current === S.played ? el('i') : '', { regular: 'PvP', pve: 'PvE', pvpseason: 'Seasonal' }[S.current] || S.profile); badge.textContent = S.quests.length; badge.hidden = !S.quests.length;
      if (changed('maps', [S.maps, S.map, S.played])) drawMaps(); if (S.you) place(S.you); else if (you) { you = null; clearWay(); $('rClear').click(); }
      if (changed('quests', [S.quests, S.current, S.played])) drawQuests(); if (changed('marks', [S.current, S.quests.map(q => [q.id, q.steps.map(s => [s.text, [...s.spots].sort()])])])) drawMarks(); if (changed('who', [S.current, S.played]) ) for (const k of [tab, ...pops.keys()]) if (D[k] && (k === 'items' || WIDE.includes(k))) draw[k]();
      if (changed('exits', S.exits.map(x => [x.name, x.raid]).sort())) drawExits(); planTour(); followPlan(); wayOut(); drawRoute(); const f = keep.get('ovFind', ''); if (f) { keep.set('ovFind', ''); find(f); }
    }
    else if (kind === 'extra') drawExtra(d); else if (kind === 'found') drawFound(d); else if (kind === 'search') drawSearch(d); else if (kind === 'price') { prices = d; drawItems(); }
    else if (kind.startsWith('icon-')) { for (const f of waiting.get(d) || []) f(); waiting.delete(d); }
    else if (kind === 'bring') { D.bring = d; if (atPack()) drawQuests(); }
    else { D[kind] = d; if (on(kind) || kind === 'settings') draw[kind]?.(); }
  }
  window.__overlay = { frames: () => renderer.info.render.frame, look: n => { if (n) { nearest = n; helpText(); } return [yaw, pitch]; }, apply, open, exitMarks: (x, z) => { const l = mk.filter(m => m.layer === 'exfil'); if (x === undefined) return l.filter(m => m.sub !== 'not yours').map(m => m.d.textContent.slice(1)); const n = l.filter(m => Math.hypot(m.v.x - x, m.v.z - z) < 60); return n.length ? n.filter(m => m.sub !== 'not yours').length : -1; }, tour: () => ({ tour, busy: tourBusy, bad: tourBad, passed: passed.size }), find, pop, dock, pops, lookIn, state: () => ({ names: [...document.querySelectorAll('#lbl>*')].filter(d => d.style.display !== 'none').length, rings: typeof placeGrp !== 'undefined' && placeGrp.visible, marks: marks.length, quests: S?.quests.length, you, me, tab, to, plan: S?.plan && S.plan.stops.map(s => s.name + ' ' + s.leg), floor: window.__floorIdx, room: FX.flat ? (FX.flat.b.name || 'building') + ' ' + FX.flat.i : '', route: $('rRes').hidden ? '' : $('rFastD').textContent + ' / ' + $('rSafeD').textContent, hint: wayInfo(), broken: [...document.querySelectorAll('.pic img')].filter(i => i.complete && !i.naturalWidth).length, pics: document.querySelectorAll('.pic img').length }) };
  host?.addEventListener('message', e => apply(e.data)); turn();
  const start = () => { if (!window.__ready) return setTimeout(start, 100); send('ready'); open(keep.get('ovTab', 'quests').replace('bring', 'quests')); for (const k of keep.get('ovPops', '').split(',')) if (k) pop(k); }; start();
}
