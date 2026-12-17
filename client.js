(function(){
"use strict";
function iconSVG(id){
 if(id==="custom")return '<svg viewBox="0 0 24 24" width="24" height="24" fill="none" stroke="currentColor" stroke-width="1.6"><path d="M12 2 4 5v6c0 5 3 8 8 11 5-3 8-6 8-11V5z"/><path d="m8 12 3 3 5-6"/></svg>';
 if(id==="verge")return '<svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="#3a3a3c" stroke-width="1.7" stroke-linejoin="round" aria-hidden="true"><path d="M21 3L10.5 13.5M21 3l-6.8 18-3.7-7.5L3 9.8z"/></svg>';
 if(id==="firefly")return '<svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="#3a3a3c" stroke-width="1.7" stroke-linejoin="round" aria-hidden="true"><path d="M12 3c1 3.5 5 5.6 5 10a5 5 0 0 1-10 0c0-2 1-3.6 2.2-5.2.6 1.2 1.4 2 2.3 2.5C11.2 7.6 11.4 5.2 12 3z"/></svg>';
 return '<svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="#3a3a3c" stroke-width="1.7" stroke-linejoin="round" aria-hidden="true"><path d="M5 10V5.5L9 8h6l4-2.5V10a7 7 0 1 1-14 0z"/><circle cx="9.2" cy="13.5" r=".4" fill="#3a3a3c"/><circle cx="14.8" cy="13.5" r=".4" fill="#3a3a3c"/><path d="M10.8 16.2c.4.4 2 .4 2.4 0"/></svg>';
}
let animation=0,numberTarget;
function updateNumber(target,animate){
 if(numberTarget===target)return;
 numberTarget=target;
 cancelAnimationFrame(animation);
 const el=$("bigNum"),from=parseInt(el.textContent,10)||0;
 if(!animate||reduced||!target||document.hidden){text("bigNum",target||"—");return}
 let start;
 function step(ts){
  start??=ts;
  const p=Math.min(1,(ts-start)/600);
  text("bigNum",Math.round(from+(target-from)*(1-(1-p)**3)));
  if(p<1)animation=requestAnimationFrame(step);
 }
 animation=requestAnimationFrame(step);
}
const $=id=>document.getElementById(id), send=msg=>chrome.webview.postMessage(msg);
const reduced=matchMedia("(prefers-reduced-motion:reduce)").matches;
const text=(id,x)=>{let el=$(id);if(el.textContent!==String(x))el.textContent=x};
const press=(id,on)=>{let el=$(id);if(el.getAttribute("aria-pressed")!==String(on))el.setAttribute("aria-pressed",String(on))};
let rowViews=[],signature="",confirmDelete=false;
let S, sheet=-1, range=12, scan, last, action, timer;
const passed=c=>!c.enabled?"—":c.pass>=0?c.pass+" / 3":S.starting?"检测中":c.owner<0?"归属异常":c.owner===0?"未监听":"—";
const rate=c=>c.rate==="—"?"—":c.rate+"%";
const med=c=>c.median?c.median+" ms":"—";
const down=c=>!c.good&&!(c.owner===0&&!S.starting);
const disabled=c=>!c.enabled||S.foreign||S.busy||down(c)||!S.online;
const label=(c,i)=>c.node+(c.kind==="verge"&&c.delay!=="—"?" · 逐节点检测":"");
// Presentation only. Missing measurements must never be treated as zero.
const slow=c=>c?.median>=1000;
function showWarnings(c,median,success,pass){
 median.classList.toggle("amber",slow(c));
 success.classList.toggle("amber",c?.rate!=null&&c.rate!==""&&Number(c.rate)<90);
 pass.classList.toggle("amber",!!c?.enabled&&c.pass>=0&&c.pass<2);
}
function request(k){action=k;send(k)}
function makeRow(c,i){
 const id=c.kind;
 const row=document.createElement("div");
 row.className="row";row.dataset.row=i;row.tabIndex=0;row.role="button";
 row.innerHTML='<div class="client"><div class="icon">'+iconSVG(id)+'</div><div style="min-width:0"><div class="c-name"></div><div class="c-node"></div></div></div>'
   +'<div class="row-vals"><div class="val"></div><div class="val"></div><div class="val"></div></div>'
   +'<div class="op"><span class="chev" aria-hidden="true">›</span></div>';
 const current=document.createElement("span");
 current.className="in-use";
 current.innerHTML='<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 12.5l5 5L20 6.5"/></svg>使用中';
 const use=document.createElement("button");use.className="switch-btn";use.type="button";use.dataset.use=i;
 const op=row.querySelector(".op"),name=row.querySelector(".c-name"),node=row.querySelector(".c-node");
 const [median,rateVal,pass]=row.querySelectorAll(".val");
 const ms=document.createElement("b");ms.dataset.median=id;
 const unit=document.createElement("span");unit.className="unit";unit.textContent="ms";
 const pct=document.createElement("span");pct.className="unit percent";pct.textContent="%";
 $("rows").append(row);
 return {row,update(c){
  const active=i===S.active,bad=c.enabled&&down(c),action=active?current:use;
  if(name.textContent!==c.name){name.textContent=c.name;row.setAttribute("aria-label",c.name+" 详情")}
  const sub=c.enabled?c.node:"不参与选优";
  if(node.textContent!==sub){node.textContent=sub;node.title=sub}
  row.classList.toggle("paused",!c.enabled);
  row.classList.toggle("unavailable",bad);
  if(c.enabled&&c.median){
   if(ms.parentNode!==median)median.replaceChildren(ms,unit);
   if(ms.textContent!==String(c.median))ms.textContent=c.median;
  }else if(median.textContent!=="—")median.textContent="—";
  if(!c.enabled){rateVal.textContent="—"}else if(rateVal.textContent!==rate(c)){
   rateVal.textContent=c.rate;
   if(c.rate!=="—")rateVal.append(pct);
  }
  if(pass.textContent!==passed(c))pass.textContent=passed(c);
  median.classList.toggle("missing",!c.enabled||!c.median);
  rateVal.classList.toggle("missing",!c.enabled||c.rate==="—");
  pass.classList.toggle("missing",!c.enabled||c.pass<0);
  showWarnings(c.enabled?c:null,median,rateVal,pass);
  if(action.parentNode!==op){
   if(document.activeElement===use)row.focus({preventScroll:true});
   if(op.firstChild.classList.contains("chev"))op.prepend(action);
   else op.firstChild.replaceWith(action);
  }
  if(!active){
   const caption=!c.enabled?"已停用":bad?"不可用":c.owner===0&&!c.run?"启动":"切换";
   if(use.textContent!==caption)use.textContent=caption;
   use.disabled=c.enabled&&disabled(c);
  }
 }};
}
function renderRows(){
 const next=JSON.stringify(S.routes.map(r=>r.key));
 if(next!==signature){
  if(sheet>=0)dismiss();
  signature=next;$("rows").replaceChildren();rowViews=S.routes.map(makeRow);
 }
 $("emptyList").hidden=S.routes.length>0||S.configError;
 $("addClient").disabled=S.configError;
 S.routes.forEach((route,i)=>rowViews[i].update(route));
}
function renderHero(){
 let c=S.routes[S.active],on=!!c,ok=c?.good&&S.online&&!S.starting;
 text("heroName",c?.name||(S.foreign?"其他代理":"未连接"));
 text("heroNode",c?label(c,S.active):S.foreign?"保留现有代理设置，仅测速":"开启系统代理或选择一条线路");
 $("connLine").classList.toggle("off",!ok);
 text("connText",!S.online?"网络已断开":S.busy?S.detail:S.foreign?"由其他程序管理":!on?"系统代理已关闭":ok?"已连接":"连接异常");
 let delay=c?.delay&&c.delay!=="—",big=c?(delay?parseInt(c.delay):c.median):0;
 text("bigCap",delay?"节点延迟":"响应中位数");
 updateNumber(big,last&&!S.busy&&(S.active!==last.active||last.busy));
 text("heroTime",S.stamp);text("listTime",S.stamp);
 text("heroMedian",c?med(c):"—");text("heroSuccess",c?rate(c):"—");text("heroPass",c?passed(c):"—");
 showWarnings(c,$("heroMedian"),$("heroSuccess"),$("heroPass"));
 $("bigNum").classList.toggle("amber",!delay&&slow(c));
 press("tglProxy",on);press("tglAuto",S.auto);
 $("tglProxy").querySelector(".sub").textContent=on?"流量经当前线路出口":S.foreign?"由其他程序管理":"已关闭";
 const activeRows=rowViews.filter((_,i)=>S.routes[i].enabled);
 $("btnOptimize").disabled=$("tglProxy").disabled=S.busy||S.foreign||!activeRows.length;
 $("btnRetest").disabled=S.busy||!activeRows.length;$("tglAuto").disabled=S.busy;
 if(!activeRows.length&&!S.foreign){text("heroNode",S.configError?"客户端配置读取失败":S.routes.length?"点击下方客户端以启用":"点击线路列表旁的 ＋ 添加客户端")}
 $("retestIcon").classList.toggle("spin",S.busy&&!S.exitingClient);text("retestLabel",S.busy&&!S.exitingClient?"测速中":"重新测速");
 if(S.busy&&activeRows.length&&!scan&&!reduced&&action==="best"){
  let n=0;const step=()=>{activeRows.forEach(({row:r},i)=>r.classList.toggle("scanning",i===n%activeRows.length));$("scanbar").style.transform="scaleX("+((1+n++%activeRows.length)/activeRows.length)+")"};step();scan=setInterval(step,520);
 }
 if(!S.busy){action=null;if(scan){clearInterval(scan);scan=null;rowViews.forEach(({row})=>row.classList.remove("scanning"));$("scanbar").style.transform=""}}
}
function updateSheet(){
 const c=S.routes[sheet];if(!c)return;
 $("sheetIcon").innerHTML=iconSVG(c.kind);text("sheetName",c.name);
 text("sheetSub",!c.enabled?"已停用 · 不参与测速和自动优选":label(c,sheet)+(c.delay!=="—"?" · 节点延迟 "+c.delay:""));
 text("sheetMedian",med(c));text("sheetSuccess",rate(c));text("sheetPass",passed(c));
 showWarnings(c,$("sheetMedian"),$("sheetSuccess"),$("sheetPass"));
 const bars=$("sheetBars");
 bars.previousElementSibling.textContent="近 "+range+" 轮";
 bars.setAttribute("aria-label","近"+range+"轮，点击切换至"+(42-range)+"轮");
 bars.innerHTML=c.hist.slice(-range).map(n=>'<i title="'+n+'/3" class="'+["bad","warn","weak",""][n]+'"></i>').join("");
 bars.style.gap=range===12?"3.5px":"2px";
 const left=$("sheetToggle"),right=$("sheetDelete"),copy=left.firstElementChild;
 left.disabled=right.disabled=S.busy;left.title=confirmDelete?"取消删除":c.enabled?"停用并退出客户端":"启用客户端";
 const title=confirmDelete?"取消":c.enabled?"停用":"启用";
 left.classList.toggle("enable",!c.enabled&&!confirmDelete);
 left.classList.toggle("cancel",confirmDelete);
 right.classList.toggle("confirm",confirmDelete);
 left.closest(".sheet").classList.toggle("paused",!c.enabled);
 if(copy.textContent!==title){
  copy.textContent=title;
  if(!reduced&&$("overlay").classList.contains("open"))copy.animate([{opacity:0,transform:"translateY(3px)"},{opacity:1,transform:"none"}],{duration:170,easing:"ease-out"});
 }
 text("sheetDelete",confirmDelete?"确认删除":"删除");
 if(confirmDelete)text("sheetSub","仅从 Astra 删除，不会卸载客户端。");
 if(S.busy)text("sheetSub",S.detail);
}
function show(id,focus){$("app").inert=true;$(id).classList.add("open");$(focus).focus()}
function dismiss(){
 const el=document.querySelector(".overlay.open");if(!el)return;
 el.classList.remove("open");$("app").inert=false;confirmDelete=false;
 if(el.id==="addOverlay"){$("addClient").focus({preventScroll:true});return}
 (sheet>=0?document.querySelector('[data-row="'+sheet+'"]'):$("btnClose"))?.focus({preventScroll:true});sheet=-1;
}
function openRow(i){$("notice").hidden=true;sheet=i;range=12;updateSheet();show("overlay","sheetClose")}
$("rows").onclick=e=>{let b=e.target.closest("[data-use]"),r=e.target.closest("[data-row]");if(b){const i=+b.dataset.use;if(!S.routes[i].enabled)openRow(i);else if(!b.disabled)request("use:"+S.routes[i].key)}else if(r)openRow(+r.dataset.row)};
$("rows").onkeydown=e=>{if(e.target.matches(".row")&&["Enter"," "].includes(e.key)){e.preventDefault();openRow(+e.target.dataset.row)}};
$("sheetBars").title="点击切换近 12 / 30 轮";$("sheetBars").tabIndex=0;$("sheetBars").role="button";
$("sheetBars").onclick=()=>{range=42-range;updateSheet()};
$("sheetBars").onkeydown=e=>{if(["Enter"," "].includes(e.key)){e.preventDefault();$("sheetBars").click()}};
$("sheetToggle").onclick=()=>{
 if(confirmDelete){confirmDelete=false;updateSheet();return}
 const c=S.routes[sheet];if(!c||S.busy)return;
 send((c.enabled?"disable:":"enable:")+c.key)
};
$("sheetDelete").onclick=()=>{
 const c=S.routes[sheet];if(!c||S.busy)return;
 if(!confirmDelete){confirmDelete=true;updateSheet();$("sheetToggle").focus();return}
 confirmDelete=false;updateSheet();send("delete:"+c.key)
};
$("sheetClose").onclick=$("quitCancel").onclick=dismiss;
for(let name of ["overlay","quitOverlay","addOverlay"])$(name).onclick=e=>{if(e.target===$(name))dismiss()};
Object.entries({btnRetest:"test",btnOptimize:"best",tglAuto:"auto",tglProxy:"proxy",btnMaximize:"zoom"}).forEach(([id,k])=>$(id).onclick=()=>request(k));
$("btnClose").onclick=()=>{dismiss();show("quitOverlay","quitCancel")};
$("btnMinimize").onclick=$("quitConfirm").onclick=()=>{
 dismiss();if(!S.demo){send("hide");return}
 $("app").classList.add("tucked");$("tray").classList.add("show");$("btnRestore").focus();
};
$("btnRestore").onclick=()=>{$("app").classList.remove("tucked");$("tray").classList.remove("show")};
document.addEventListener("keydown",e=>{
 if(e.key==="Escape"){dismiss();return}
 if($("app").inert)return;
 if(e.key==="F5"||e.ctrlKey&&e.key.toLowerCase()==="r"){e.preventDefault();$("btnRetest").click()}
});
function notice(msg){
 const el=$("notice");clearTimeout(timer);el.textContent=msg;el.hidden=false;timer=setTimeout(()=>el.hidden=true,4200)
}
// Do not leave WebView2's automatic first-button focus ring after a tray restore.
// Preserve intentional keyboard focus.
let restoreFocus;
document.addEventListener("visibilitychange",()=>{
 if(document.hidden){restoreFocus=document.activeElement;return}
 requestAnimationFrame(()=>{
  if(document.activeElement===$("btnRetest")&&restoreFocus!==document.activeElement){
   if(restoreFocus?.isConnected&&restoreFocus!==document.body&&!restoreFocus.disabled)
    restoreFocus.focus({preventScroll:true});
   else document.activeElement.blur();
  }
  restoreFocus=null;
 });
});
chrome.webview.addEventListener("message",e=>{
 if(typeof e.data==="string"&&e.data.startsWith("viewport ")){
  if(!document.body.classList.contains("sizing"))document.body.classList.add("sizing");
  const [,w,h]=e.data.split(" "),ratio=window.devicePixelRatio;
  $("app").style.width=(w/ratio)+"px";
  if($("app").inert)document.documentElement.style.setProperty("--frame-width",(w/ratio)+"px");
  document.documentElement.style.setProperty("--frame-height",(h/ratio)+"px");
  return;
 }
 if(e.data==="rest"){
  document.body.classList.remove("sizing");
  $("app").style.removeProperty("width");
  document.documentElement.style.removeProperty("--frame-width");
  document.documentElement.style.removeProperty("--frame-height");
 }
 if(e.data==="motion"||e.data==="rest"){document.body.classList.toggle("motion",e.data==="motion");return}
 if(e.data==="confirm"){$("btnClose").click();return}
 if(e.data.eventName){handleAdd(e.data);return}
 last=S;S=e.data;
 document.body.classList.toggle("maximized",S.zoom);press("btnMaximize",S.zoom);
 $("btnMaximize").title=S.zoom?"还原":"放大";
 $("btnMaximize").setAttribute("aria-label",S.zoom?"还原窗口":"放大窗口");
 renderRows();renderHero();updateSheet();if($("addOverlay").classList.contains("open"))saveState();
 if(S.alert&&(last?.alert!==S.alert||last?.busy&&!S.busy))notice(S.alert);
 else if(last?.busy&&!S.busy&&!S.demo)notice(S.detail);
 document.documentElement.style.visibility="visible";
});
let choices=[],coreIndex=-1,waiting=false;
const chooser=$("clientChoices"),portField=$("clientPort"),nameField=$("clientName");
const normalHelp="只添加你信任的程序。Astra 会启动已启用的客户端。";
function help(msg,error=false){text("addHelp",msg);$("addHelp").classList.toggle("problem",error)}
function saveState(){
 $("addSave").disabled=S.busy||waiting||!choices[chooser.value];
 $("pickCore").disabled=!choices[chooser.value]||waiting;
 $("pickFile").disabled=chooser.disabled=waiting;
 text("addSave",S.busy?"等待测速完成":"添加")
}
function choose(){
 const x=choices[chooser.value];coreIndex=-1;
 text("exeLabel",x?.path||"");text("coreLabel",x?.core||"");
 nameField.value=x?.name||"";nameField.readOnly=!!x&&x.kind!=="custom";
 portField.value=x?.port||"";
 $("advanced").open=false;help(normalHelp);saveState()
}
function handleAdd(data){
 if(!$("addOverlay").classList.contains("open"))return;
 waiting=false;
 if(data.eventName==="added"){dismiss();return}
 if(data.eventName==="problem"){help(data.message,true);saveState();return}
 if(data.eventName==="choices"){
  choices=data.offers;
  if(data.mode==="core"){
   coreIndex=choices.length-1;text("coreLabel",choices[coreIndex].path);help(normalHelp)
  }else{
   chooser.replaceChildren();
   if(!choices.length)chooser.add(new Option("未识别到新客户端",""));
   choices.forEach((x,i)=>chooser.add(new Option(x.name,String(i))));
   if(data.mode==="pick")chooser.value=String(choices.length-1);
   choose()
  }
 }
 saveState()
}
function discover(k){waiting=true;saveState();send(k)}
$("addClient").onclick=$("emptyList").onclick=()=>{
 $("notice").hidden=true;choices=[];chooser.replaceChildren(new Option("正在识别…",""));choose();
 show("addOverlay","addClose");discover("find")
};
$("addClose").onclick=dismiss;
chooser.onchange=choose;
$("pickFile").onclick=()=>discover("pick");
$("pickCore").onclick=()=>discover("core");
$("addForm").onsubmit=e=>{
 e.preventDefault();if($("addSave").disabled)return;
 waiting=true;saveState();
 send("add:"+JSON.stringify({choice:chooser.value,name:nameField.value,port:portField.value,core:String(coreIndex)}))
};
send("ready");
})();
