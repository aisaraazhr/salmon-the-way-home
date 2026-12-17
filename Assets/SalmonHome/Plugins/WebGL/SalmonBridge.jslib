mergeInto(LibraryManager.library, {
  SalmonJourneyComplete: function (seconds, leaps, setbacks) {
    var detail = {type:'salmon-complete', seconds:seconds, leaps:leaps, setbacks:setbacks};
    window.dispatchEvent(new CustomEvent('salmon-complete', {detail:detail}));
    if (window.parent !== window) window.parent.postMessage(detail, window.location.origin);
  }
});
