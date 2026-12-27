"use strict";
const $ = id => document.getElementById(id);
const labels = {Requested:"Đang tìm tài xế",Matched:"Đã ghép tài xế",InProgress:"Đang di chuyển",Completed:"Hoàn thành",Cancelled:"Đã hủy"};
const order = ["Requested","Matched","InProgress","Completed"];
let trips = [], selected = null, userId = null, socket = null, retry = null, refreshVersion = 0, busy = false;
let liveGeneration = 0;
function element(tag, text, cls) { const e = document.createElement(tag); if(text != null) e.textContent = text; if(cls) e.className=cls; return e; }
function message(id,text="",error=false){const e=$(id);e.textContent=text;e.classList.toggle("error",error);}
function connection(text,online=false){$("connection").textContent=text;$("connection").classList.toggle("online",online);}
function date(value){return value ? new Date(value).toLocaleString("vi-VN") : "—";}
function badge(status){return element("span",labels[status] || status,"status "+status);}
async function api(path,options){
 const response=await fetch(path,options);
 if(!response.ok){const body=await response.text();let problem=body;try{const parsed=JSON.parse(body);problem=typeof parsed==="string"?parsed:(parsed.detail||parsed.title||body);}catch{}throw new Error(problem||("HTTP "+response.status));}
 return response.json();
}
function render(){
 const list=$("trips");list.replaceChildren();
 if(!trips.length)list.append(element("p","Chưa có chuyến xe.","muted"));
 for(const t of trips){
  const item=element("button",null,"trip-item"+(selected===t.id?" active":""));item.type="button";item.setAttribute("aria-pressed",String(selected===t.id));
  const line=element("div",null,"trip-line");line.append(element("small","#"+t.id),badge(t.status));
  item.append(line,element("strong",t.pickupLocation+" → "+t.destination),element("small",date(t.createdAt)));
  item.addEventListener("click",()=>selectTrip(t.id));list.append(item);
 }
 const t=trips.find(x=>x.id===selected);const detail=$("details");detail.replaceChildren();$("actions").replaceChildren();
 $("tripId").textContent=t?"#"+t.id:"Chưa chọn";
 if(!t){detail.append(element("p","Chọn một chuyến để theo dõi.","muted"));return;}
 detail.append(badge(t.status));
 const dl=element("dl");for(const [key,val] of [["Điểm đón",t.pickupLocation],["Điểm đến",t.destination],["Tài xế",t.driverId==null?"Chưa có":"#"+t.driverId],["Cập nhật",date(t.updatedAt)]])dl.append(element("dt",key),element("dd",val));
 detail.append(dl);const steps=element("ol",null,"steps");if(t.status==="Cancelled"){steps.append(element("li",labels.Cancelled,"done"));}else{for(const s of order)steps.append(element("li",labels[s],order.indexOf(s)<=order.indexOf(t.status)?"done":""));}detail.append(steps);
 const buttons=t.status==="Requested"?[["Cancelled","Hủy chuyến"]]:t.status==="Matched"?[["InProgress","Bắt đầu chuyến"],["Cancelled","Hủy chuyến"]]:t.status==="InProgress"?[["Completed","Hoàn thành chuyến"]]:[];
 for(const [status,title] of buttons){const b=element("button",title,status==="Cancelled"?"danger":"");b.type="button";b.disabled=busy;b.addEventListener("click",()=>changeStatus(t.id,status));$("actions").append(b);}
}
function selectTrip(id){if(selected===id)return;selected=id;message("detailNotice");render();connectLive();}
// Refresh toàn bộ dữ liệu từ API; không coi thông báo là dữ liệu cuối cùng.
async function refresh(){
 const version=++refreshVersion; const uid=userId;
 try{
  const [list,drivers]=await Promise.all([uid?api("/users/"+uid+"/trips"):Promise.resolve([]),api("/drivers/available")]);
  if(version!==refreshVersion)return;
  trips=list; $("availableCount").textContent=drivers.length;
  $("drivers").replaceChildren(...(drivers.length?drivers.map(d=>element("li",d.fullName)): [element("li","Chưa có tài xế rảnh")]));
  if(selected!==null&&!trips.some(t=>t.id===selected)){selected=null;connectLive();}
  message("historyError");render();
 }catch(e){if(version===refreshVersion){message("historyError","Không tải được dữ liệu: "+e.message,true);$("availableCount").textContent="—";}}
}
async function changeStatus(id,status){
 if(busy)return;busy=true;render();message("detailNotice");
 try{await api("/trips/"+id+"/status",{method:"PATCH",headers:{"Content-Type":"application/json"},body:JSON.stringify({status})});if(selected===id)message("detailNotice","Đã cập nhật trạng thái.");}
 catch(e){if(selected===id)message("detailNotice",e.message,true);}
 finally{busy=false;await refresh();render();}
}
$("booking").addEventListener("submit",async e=>{
 e.preventDefault();if(!userId)return;
 const uid=userId, pickupLocation=$("pickup").value.trim(),destination=$("destination").value.trim();
 if(!pickupLocation||!destination){message("notice","Vui lòng nhập đủ địa điểm.",true);return;}
 $("bookButton").disabled=true;message("notice","Đang tạo chuyến...");
 try{
  const t=await api("/trips",{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify({userId:uid,pickupLocation,destination})});
  $("pickup").value="";$("destination").value="";
  message("notice","Đã tạo chuyến #"+t.id+".");
  await refresh(); if(uid===userId){selectTrip(t.id);await refresh();}
 }catch(e){message("notice",e.message,true);}finally{$("bookButton").disabled=false;}
});
$("passenger").addEventListener("change",()=>{userId=Number($("passenger").value)||null;selected=null;trips=[];render();connectLive();refresh();});
$("refresh").addEventListener("click",refresh);
// SignalR JSON protocol qua WebSocket, không cần CDN. Mỗi socket chỉ theo dõi một chuyến.
const separator=String.fromCharCode(30);
function connectLive(){
 const generation=++liveGeneration;clearTimeout(retry);if(socket){socket.close();socket=null;}
 if(selected===null){connection("Chưa chọn chuyến");return;}
 const id=selected;
 connection("Đang kết nối…");
 const url=new URL("/hubs/trips",location.href);url.protocol=location.protocol==="https:"?"wss:":"ws:";
 let ws;try{ws=new WebSocket(url);}catch{connection("Đồng bộ qua API");retry=setTimeout(()=>{if(generation===liveGeneration)connectLive();},3000);return;}
 socket=ws;let handshaken=false,joined=false,buffer="";
 const send=payload=>{if(ws.readyState===WebSocket.OPEN)ws.send(JSON.stringify(payload)+separator);};
 const deadline=setTimeout(()=>{if(!joined)ws.close();},10000);
 const ping=setInterval(()=>{if(handshaken)send({type:6});},15000);
 ws.onopen=()=>send({protocol:"json",version:1});
 ws.onmessage=e=>{
  if(generation!==liveGeneration)return;
  buffer+=String(e.data);let cut;
  try{while((cut=buffer.indexOf(separator))!==-1){
   const raw=buffer.slice(0,cut);buffer=buffer.slice(cut+1);if(!raw)continue;
   const m=JSON.parse(raw);
   if(!handshaken){if(m.error){ws.close();return;}handshaken=true;send({type:1,invocationId:"join",target:"JoinTrip",arguments:[id]});continue;}
   if(m.type===3&&m.invocationId==="join"){if(m.error){ws.close();return;}joined=true;clearTimeout(deadline);connection("Đang theo dõi trực tiếp",true);refresh();}
   if(m.type===1&&m.target==="TripStatusChanged"&&m.arguments?.[0]?.tripId===id){refresh();}
   if(m.type===7){ws.close();return;}
  }}catch{ws.close();}
 };
 ws.onerror=()=>ws.close();
 ws.onclose=()=>{clearTimeout(deadline);clearInterval(ping);if(generation!==liveGeneration)return;socket=null;connection("Đồng bộ qua API");retry=setTimeout(()=>{if(generation===liveGeneration)connectLive();},3000);};
}
async function init(){
 try{const passengers=await api("/passengers");$("passenger").replaceChildren(...passengers.map(p=>{const o=element("option",p.fullName);o.value=p.id;return o;}));userId=Number($("passenger").value)||null;$("passenger").disabled=!userId;$("bookButton").disabled=!userId;await refresh();}
 catch(e){message("notice","Không tải được hành khách: "+e.message,true);}
}
setInterval(refresh,5000);init();
