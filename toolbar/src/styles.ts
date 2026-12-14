// Styles inside the toolbar's shadow root. Sizes are in px so the page's root font size cannot
// change them; browser zoom still scales them.

export const TOOLBAR_CSS = `
:host{all:initial!important;display:block!important}
*{box-sizing:border-box}
.root{--c:#1d4ed8;--ch:#173eb1;font:16px/1.5 system-ui,-apple-system,"Segoe UI",Roboto,Arial,sans-serif;color:#1a1a1a;letter-spacing:normal;word-spacing:normal;text-align:start}
.inv .launch,.inv .panel{filter:invert(1) hue-rotate(180deg)}
.launch{position:fixed;z-index:2147483646;bottom:16px;right:16px;width:48px;height:48px;padding:0;margin:0;border:2px solid #fff;border-radius:50%;background:var(--c);color:#fff;cursor:pointer;display:grid;place-items:center;box-shadow:0 2px 6px rgba(0,0,0,.35)}
.left .launch{right:auto;left:16px}
.launch:hover{background:var(--ch)}
.launch svg{width:28px;height:28px}
.panel{position:fixed;z-index:2147483647;bottom:76px;right:16px;width:min(352px,calc(100vw - 16px));max-height:calc(100vh - 92px);overflow:auto;overflow-wrap:anywhere;background:#fff;color:#1a1a1a;border:2px solid #1a1a1a;border-radius:12px;padding:16px;box-shadow:0 8px 24px rgba(0,0,0,.35)}
.left .panel{right:auto;left:16px}
@media (max-width:400px){.panel,.left .panel{right:8px;left:8px;width:auto}}
@media (max-height:420px){.panel{bottom:8px;max-height:calc(100vh - 16px)}}
.panel[hidden],.guide[hidden]{display:none}
.head{display:flex;align-items:center;justify-content:space-between;gap:8px;margin-bottom:8px}
h2{font-size:20px;line-height:1.3;margin:0;font-weight:700;color:#1a1a1a}
p{margin:0 0 12px;font-size:14px;color:#3d3d3d}
.close{width:40px;height:40px;flex:none;display:grid;place-items:center;padding:0;border:2px solid #6b6b6b;border-radius:8px;background:#fff;color:#1a1a1a;cursor:pointer}
.close svg{width:20px;height:20px}
.field{display:grid;grid-template-columns:1fr auto;align-items:center;gap:8px;margin:0 0 10px}
label{font-size:15px;cursor:pointer}
select{font:inherit;font-size:15px;min-height:36px;min-width:132px;max-width:100%;padding:4px 8px;border:2px solid #6b6b6b;border-radius:6px;background:#fff;color:#1a1a1a}
fieldset{border:2px solid #6b6b6b;border-radius:8px;margin:4px 0 12px;padding:8px 12px 4px}
legend{font-size:15px;font-weight:600;padding:0 4px}
.radios{display:grid;grid-template-columns:1fr 1fr;gap:2px 8px}
.check{display:flex;align-items:center;gap:10px;min-height:36px;margin:0}
input{width:24px;height:24px;margin:0;flex:none;accent-color:var(--c);cursor:pointer}
.toggles{margin:0 0 12px}
.hint{margin:0 0 8px}
.btns{display:grid;grid-template-columns:1fr 1fr;gap:8px;margin:0 0 10px}
.btn{min-height:40px;font:inherit;font-size:15px;font-weight:600;padding:4px 8px;border:2px solid var(--c);border-radius:8px;background:var(--c);color:#fff;cursor:pointer}
#r-stop{background:#fff;color:var(--c)}
.list{display:grid;gap:8px;margin:0 0 10px}
.sign{text-align:start;width:100%}
.sign .detail{display:block;font-weight:400;font-size:14px}
.btn:hover{background:var(--ch);color:#fff}
.reset{width:100%;min-height:44px;font:inherit;font-weight:600;border:2px solid var(--c);border-radius:8px;background:#fff;color:var(--c);cursor:pointer;margin-top:4px}
.reset:hover{background:var(--c);color:#fff}
.close:hover{background:#f0f0f0}
.status{font-size:14px;margin:8px 0 0;min-height:1px}
:focus{outline:none}
:focus-visible{outline:3px solid var(--c);outline-offset:2px;box-shadow:0 0 0 2px #fff}
.launch:focus-visible{outline:3px solid #1a1a1a;box-shadow:0 0 0 2px #fff,0 0 0 7px #ffbf47}
.guide{position:fixed;z-index:2147483645;left:0;right:0;height:12px;margin-top:-6px;pointer-events:none;background:rgba(0,0,0,.08);border-top:3px solid #1a1a1a;border-bottom:3px solid #ffbf47}
.sr{position:absolute;width:1px;height:1px;overflow:hidden;clip:rect(0 0 0 0);clip-path:inset(50%);white-space:nowrap}
@media (forced-colors:active){
.launch,.close,.reset,.btn,select,.panel,fieldset{border-color:ButtonText}
.btn{background:ButtonFace;color:ButtonText}
.launch{background:ButtonFace;color:ButtonText}
.guide{background:Highlight;border-color:CanvasText}
:focus-visible{outline-color:Highlight}
}
@media (prefers-reduced-motion:reduce){*{transition:none!important;animation:none!important}}
`
