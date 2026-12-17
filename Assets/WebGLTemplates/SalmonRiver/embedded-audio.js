/* Audio unlock stays subject to the visitor's browser policy. */
(()=>{
 const contexts=new Set();
 function report(){const blocked=[...contexts].some(context=>context.state==='suspended');if(parent!==window)parent.postMessage({type:'salmon-audio-state',blocked},location.origin);}
 const Native=window.AudioContext||window.webkitAudioContext;
 if(Native){class SalmonAudioContext extends Native{constructor(...args){super(...args);contexts.add(this);this.addEventListener('statechange',report);queueMicrotask(()=>{report();window.resumeSalmonAudio();});}}window.AudioContext=SalmonAudioContext;if(window.webkitAudioContext)window.webkitAudioContext=SalmonAudioContext;}
 window.resumeSalmonAudio=()=>{for(const context of contexts){if(context.state==='suspended')context.resume().then(report).catch(report);}report();};
 document.addEventListener('pointerdown',window.resumeSalmonAudio,{capture:true,passive:true});document.addEventListener('keydown',window.resumeSalmonAudio,{capture:true});
 window.addEventListener('salmon-ready',()=>{window.resumeSalmonAudio();if(parent!==window)parent.postMessage({type:'salmon-ready'},location.origin);});
 window.salmonAudioStatus=()=>[...contexts].map(context=>context.state);
})();
