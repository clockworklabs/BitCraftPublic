mergeInto(LibraryManager.library, {
  GetPlayerIdUrlParamValue: function (dataArray) {
    var url = new URL(window.location.href);
	var playerId = parseInt(url.searchParams.get("playerId"));
	if (playerId !== undefined) {
		HEAPU32[dataArray >> 2] = playerId;
	}
  }
})