/* Keep wheel/trackpad navigation available over the embedded Unity canvas. */
(()=>{
 if(parent===window||!new URLSearchParams(location.search).has('embedded'))return;
 window.addEventListener('wheel',event=>{
  if(event.ctrlKey||document.fullscreenElement)return;
  const scale=event.deltaMode===1?16:event.deltaMode===2?innerHeight:1;
  if(!event.deltaY)return;
  event.preventDefault();event.stopImmediatePropagation();
  parent.postMessage({type:'salmon-scroll',deltaY:event.deltaY*scale},location.origin);
 },{capture:true,passive:false});
})();
