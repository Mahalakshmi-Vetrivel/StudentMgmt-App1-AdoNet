// Tests for authService (login / logout / role detection).
describe('authService', function () {
  var authService, $httpBackend;

  beforeEach(module('studentApp', 'templates')); // app + preloaded views
  beforeEach(inject(function (_authService_, _$httpBackend_) {
    authService = _authService_;
    $httpBackend = _$httpBackend_;
    localStorage.clear();
  }));
  afterEach(function () {
    $httpBackend.verifyNoOutstandingExpectation();
    $httpBackend.verifyNoOutstandingRequest();
    localStorage.clear();
  });

  it('login success stores the token and exposes the user role', function () {
    var token = makeFakeToken('Teacher');
    $httpBackend.expectPOST('/api/auth/login', { email: 'teacher@test.com', password: 'Pass@123' })
      .respond(200, { token: token, role: 'Teacher' });

    authService.login('teacher@test.com', 'Pass@123');
    $httpBackend.flush();

    expect(localStorage.getItem('token')).toBe(token);
    expect(authService.isLoggedIn()).toBe(true);
    expect(authService.isTeacher()).toBe(true);
    expect(authService.getUser().name).toBe('Test Teacher');
  });

  it('login failure (401) rejects and does NOT store a token', function () {
    var failed = false;
    $httpBackend.expectPOST('/api/auth/login')
      .respond(401, { status: 401, message: 'Invalid email or password.' });

    authService.login('x@test.com', 'wrong').catch(function () { failed = true; });
    $httpBackend.flush();

    expect(failed).toBe(true);
    expect(localStorage.getItem('token')).toBeNull();
    expect(authService.isLoggedIn()).toBe(false);
  });

  it('a Student token is logged in but is NOT a teacher', function () {
    localStorage.setItem('token', makeFakeToken('Student'));

    expect(authService.isLoggedIn()).toBe(true);
    expect(authService.isTeacher()).toBe(false);
  });

  it('an expired token counts as logged out', function () {
    localStorage.setItem('token', makeFakeToken('Teacher', -60)); // expired 1 minute ago

    expect(authService.isLoggedIn()).toBe(false);
  });

  it('logout removes the token', function () {
    localStorage.setItem('token', makeFakeToken('Teacher'));

    authService.logout();

    expect(localStorage.getItem('token')).toBeNull();
  });
});
