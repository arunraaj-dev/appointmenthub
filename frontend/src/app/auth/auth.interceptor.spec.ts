import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  let http: HttpClient;
  let controller: HttpTestingController;
  let token: string | null;

  beforeEach(() => {
    token = 'test-access-token';
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        {
          provide: AuthService,
          useValue: {
            get accessToken(): string | null {
              return token;
            },
          },
        },
      ],
    });
    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
  });

  afterEach(() => controller.verify());

  it('attaches the in-memory token to protected API requests', () => {
    http.get('/api/appointments').subscribe();

    const request = controller.expectOne('/api/appointments');
    expect(request.request.headers.get('Authorization')).toBe('Bearer test-access-token');
    request.flush([]);
  });

  it('does not attach the token to public, authentication, or external requests', () => {
    http.get('/api/public/organizations/demo/booking/options').subscribe();
    http.post('/api/auth/login', {}).subscribe();
    http.get('https://example.test/api/appointments').subscribe();

    for (const url of [
      '/api/public/organizations/demo/booking/options',
      '/api/auth/login',
      'https://example.test/api/appointments',
    ]) {
      const request = controller.expectOne(url);
      expect(request.request.headers.has('Authorization')).toBe(false);
      request.flush({});
    }
  });

  it('leaves protected requests unchanged when there is no session token', () => {
    token = null;
    http.get('/api/appointments').subscribe();

    const request = controller.expectOne('/api/appointments');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush([]);
  });
});
