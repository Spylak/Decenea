window.blazorExtensions = {
    Home: function (obj) {
        window.location.href = obj;
    },
    SendLocalEmail: function (mailto, subject, body) {
        var link = document.createElement('a');
        var uri = "mailto:" + mailto + "?";
        if (!isEmpty(subject)) {
            uri = uri + "subject=" + subject;
        }

        if (!isEmpty(body)) {
            if (!isEmpty(subject)) { // We already appended one querystring parameter, add the '&' separator
                uri = uri + "&"
            }

            uri = uri + "body=" + body;
        }

        uri = encodeURI(uri);
        uri = uri.substring(0, 2000); // Avoid exceeding querystring limits.
        console.log('Clicking SendLocalEmail link:', uri);

        link.href = uri;
        document.body.appendChild(link); // Needed for Firefox
        link.click();
        document.body.removeChild(link);
    },
    Log : function (obj){
        console.log(obj);
    },
    Home : function (obj){
        window.location.href=obj;
    }
};
function isEmpty(str) {
    return (!str || str.length === 0);
}
window.decenea = {
    // Saves text produced by the API (e.g. a CSV export) as a file.
    downloadText: function (fileName, contentType, text) {
        const url = URL.createObjectURL(new Blob([text], { type: contentType }));
        const link = document.createElement('a');
        link.href = url;
        link.download = fileName;
        document.body.appendChild(link);
        link.click();
        link.remove();
        URL.revokeObjectURL(url);
    }
};
