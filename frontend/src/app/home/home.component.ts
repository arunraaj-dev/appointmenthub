import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-home',
  imports: [RouterLink],
  template: `
    <main class="home">
      <header class="home__top">
        <a class="brand" routerLink="/" aria-label="AppointmentHub home">
          <span class="brand__mark">ah</span>
          <span>AppointmentHub</span>
        </a>
        <nav aria-label="Account">
          <a routerLink="/login">Sign in</a>
          <a class="home__create" routerLink="/register">Create a workspace</a>
        </nav>
      </header>
      <section class="home__content">
        <p class="eyebrow">Simple scheduling, thoughtfully handled</p>
        <h1>Make time for what matters.</h1>
        <p class="home__copy">
          Your appointment starts with a few simple choices. Open your provider's booking link to
          choose a service and a time that works for you.
        </p>
        <p class="home__hint">Booking pages use a link like <code>/book/org-123</code>.</p>
        <div class="home__actions">
          <a class="home__primary" routerLink="/register"
            >Create your workspace <span aria-hidden="true">→</span></a
          >
          <a class="home__secondary" routerLink="/login">Sign in</a>
        </div>
      </section>
      <footer>AppointmentHub · Appointments made easier</footer>
    </main>
  `,
  styles: `
    .home {
      display: flex;
      min-height: 100vh;
      flex-direction: column;
      padding: clamp(1.5rem, 5vw, 4rem);
      background:
        radial-gradient(ellipse at 82% 17%, rgb(198 225 214 / 46%), transparent 32rem), #f7f8f6;
    }

    .home__top {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 1rem;
    }

    .home__top nav,
    .home__actions {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0.75rem;
    }

    .home__top nav a,
    .home__secondary {
      color: #315a55;
      font-size: 0.9rem;
      font-weight: 650;
      text-decoration: none;
    }

    .home__create,
    .home__primary {
      display: inline-flex;
      min-height: 44px;
      align-items: center;
      justify-content: center;
      gap: 0.5rem;
      padding: 0 1rem;
      border-radius: 11px;
      background: #2f6864;
      color: white !important;
      text-decoration: none;
      font-size: 0.88rem;
      font-weight: 700;
    }

    .home__primary:hover,
    .home__create:hover {
      background: #245550;
    }

    .home__actions {
      margin-top: 1.5rem;
    }

    .brand {
      display: inline-flex;
      width: fit-content;
      align-items: center;
      gap: 0.75rem;
      font-weight: 750;
      text-decoration: none;
    }

    .brand__mark {
      display: grid;
      width: 2.5rem;
      height: 2.5rem;
      place-items: center;
      border-radius: 12px;
      background: #2f6864;
      color: white;
      font-size: 0.9rem;
      letter-spacing: -0.05em;
    }

    .home__content {
      width: min(100%, 680px);
      margin: auto;
      padding-block: 5rem;
    }

    .eyebrow {
      color: #39716a;
      font-size: 0.8rem;
      font-weight: 750;
      letter-spacing: 0.12em;
      text-transform: uppercase;
    }

    h1 {
      max-width: 620px;
      margin: 1.25rem 0;
      font-size: clamp(3rem, 8vw, 5.5rem);
      letter-spacing: -0.065em;
      line-height: 0.98;
    }

    .home__copy {
      max-width: 520px;
      color: #576768;
      font-size: 1.15rem;
      line-height: 1.7;
    }

    .home__hint {
      display: inline-block;
      margin-top: 1rem;
      padding: 0.75rem 1rem;
      border: 1px solid #dfe7e3;
      border-radius: 10px;
      background: white;
      color: #576768;
    }

    code {
      color: #245c55;
      font-weight: 650;
    }

    footer {
      color: #71807e;
      font-size: 0.85rem;
    }

    @media (max-width: 520px) {
      .home__top nav a:first-child {
        display: none;
      }

      .home__actions {
        align-items: flex-start;
        flex-direction: column;
      }
    }
  `,
})
export class HomeComponent {}
