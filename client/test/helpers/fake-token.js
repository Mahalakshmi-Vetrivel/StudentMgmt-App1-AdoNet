// Builds a FAKE JWT for tests: "header.payload.signature".
// Only the payload matters to the frontend (it never checks the signature - the API does).
// role: 'Teacher' or 'Student'. expiresInSeconds can be negative to make an expired token.
window.makeFakeToken = function (role, expiresInSeconds) {
  function base64Url(obj) {
    return btoa(JSON.stringify(obj)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
  }
  var seconds = expiresInSeconds === undefined ? 3600 : expiresInSeconds;
  var payload = {
    sub: '1',
    name: 'Test ' + role,
    email: role.toLowerCase() + '@test.com',
    role: role,
    exp: Math.floor(Date.now() / 1000) + seconds
  };
  return base64Url({ alg: 'HS256', typ: 'JWT' }) + '.' + base64Url(payload) + '.fake-signature';
};
