import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../auth/auth.service';

@Component({
  selector: 'app-admin-shell',
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  template: `
    <div class="shell">
      <aside class="sidebar">
        <a class="brand" routerLink="/app/overview">
          <span class="brand-mark">ah</span><span>AppointmentHub</span>
        </a>
        <div class="workspace">
          <span class="workspace-mark">AH</span>
          <span
            ><strong>My workspace</strong><small>{{ roleLabel }}</small></span
          >
        </div>
        <p class="nav-label">Workspace</p>
        <nav aria-label="Main navigation">
          <a routerLink="/app/overview" routerLinkActive="active">
            <span aria-hidden="true">⌂</span>Overview
          </a>
          @if (canManageWorkspace) {
            <a routerLink="/app/appointments" routerLinkActive="active"
              ><span aria-hidden="true">◷</span>Appointments</a
            >
          }
        </nav>
        @if (canManageWorkspace) {
          <p class="nav-label">Manage</p>
          <nav aria-label="Workspace management">
            <a routerLink="/app/services" routerLinkActive="active"
              ><span aria-hidden="true">✳</span>Services</a
            >
            <a routerLink="/app/locations" routerLinkActive="active"
              ><span aria-hidden="true">⌖</span>Locations</a
            >
            <a routerLink="/app/team" routerLinkActive="active"
              ><span aria-hidden="true">♧</span>Team</a
            >
            <a routerLink="/app/schedule" routerLinkActive="active"
              ><span aria-hidden="true">▦</span>Schedule & time off</a
            >
            <a routerLink="/app/online-booking" routerLinkActive="active"
              ><span aria-hidden="true">↗</span>Online booking</a
            >
          </nav>
        } @else {
          <p class="nav-label">Workspace</p>
          <nav aria-label="Workspace information">
            <a routerLink="/app/locations" routerLinkActive="active"
              ><span aria-hidden="true">⌖</span>Locations</a
            >
          </nav>
        }
        <div class="sidebar-spacer"></div>
        <div class="profile">
          <span class="profile-mark">{{ initials }}</span>
          <span class="profile-copy"
            ><strong>Signed-in account</strong><small>{{ roleLabel }}</small></span
          >
          <button type="button" class="logout" (click)="logout()" aria-label="Sign out">↪</button>
        </div>
      </aside>
      <div class="main-column">
        <header class="topbar">
          <span class="mobile-brand"><span class="brand-mark">ah</span>AppointmentHub</span>
          <span class="topbar-note">Manage your schedule with clarity.</span>
          @if (canManageWorkspace) {
            <button type="button" class="topbar-link" routerLink="/app/online-booking">
              Preview booking page ↗
            </button>
          }
        </header>
        <main class="content"><router-outlet /></main>
      </div>
    </div>
  `,
  styles: `
    .shell {
      min-height: 100vh;
      display: grid;
      grid-template-columns: 250px minmax(0, 1fr);
      background: #f7f8f6;
      color: #1d2b29;
    }
    .sidebar {
      position: sticky;
      top: 0;
      display: flex;
      height: 100vh;
      flex-direction: column;
      padding: 22px 15px 16px;
      border-right: 1px solid #e4e9e5;
      background: rgb(255 255 255 / 88%);
    }
    .brand,
    .mobile-brand {
      display: inline-flex;
      align-items: center;
      gap: 0.7rem;
      font-size: 15px;
      font-weight: 760;
      letter-spacing: -0.035em;
      text-decoration: none;
    }
    .brand {
      padding: 0 10px 24px;
    }
    .brand-mark {
      display: grid;
      width: 39px;
      height: 39px;
      flex: 0 0 auto;
      place-items: center;
      border-radius: 12px;
      background: #2f6864;
      color: #fff;
      font-size: 14px;
      font-weight: 850;
    }
    .workspace {
      display: flex;
      align-items: center;
      gap: 10px;
      margin: 0 4px 24px;
      padding: 11px;
      border: 1px solid #e4e9e5;
      border-radius: 13px;
    }
    .workspace-mark {
      display: grid;
      width: 32px;
      height: 32px;
      place-items: center;
      border-radius: 10px;
      background: #e9e3d6;
      color: #695b3f;
      font-size: 11px;
      font-weight: 800;
    }
    .workspace strong,
    .workspace small,
    .profile-copy strong,
    .profile-copy small {
      display: block;
    }
    .workspace strong,
    .profile-copy strong {
      font-size: 11px;
    }
    .workspace small,
    .profile-copy small {
      margin-top: 3px;
      color: #6b7976;
      font-size: 10px;
    }
    .nav-label {
      margin: 0 11px 8px;
      color: #93a09d;
      font-size: 10px;
      font-weight: 800;
      letter-spacing: 0.12em;
      text-transform: uppercase;
    }
    nav {
      display: grid;
      gap: 4px;
      margin-bottom: 20px;
    }
    nav a {
      display: flex;
      min-height: 41px;
      align-items: center;
      gap: 11px;
      padding: 8px 11px;
      border-radius: 10px;
      color: #596966;
      font-size: 12px;
      font-weight: 600;
      text-decoration: none;
    }
    nav a span {
      width: 20px;
      color: currentColor;
      font-size: 15px;
      text-align: center;
    }
    nav a:hover {
      background: #f2f6f3;
      color: #245550;
    }
    nav a.active {
      background: #e6f0ec;
      color: #245550;
      font-weight: 730;
    }
    .sidebar-spacer {
      flex: 1;
    }
    .profile {
      display: flex;
      align-items: center;
      gap: 9px;
      padding: 14px 8px 0;
      border-top: 1px solid #e4e9e5;
    }
    .profile-mark {
      display: grid;
      width: 34px;
      height: 34px;
      place-items: center;
      border-radius: 50%;
      background: #eff5f0;
      color: #245550;
      font-size: 10px;
      font-weight: 800;
    }
    .profile-copy {
      min-width: 0;
      flex: 1;
    }
    .logout {
      width: 31px;
      height: 31px;
      border: 0;
      border-radius: 9px;
      background: transparent;
      color: #65736f;
      font-size: 17px;
      cursor: pointer;
    }
    .logout:hover {
      background: #f2f6f3;
      color: #245550;
    }
    .main-column {
      min-width: 0;
    }
    .topbar {
      display: flex;
      min-height: 70px;
      align-items: center;
      justify-content: space-between;
      gap: 14px;
      padding: 12px clamp(20px, 4vw, 55px);
      border-bottom: 1px solid #e4e9e5;
      background: rgb(255 255 255 / 50%);
    }
    .topbar-note {
      color: #6b7976;
      font-size: 12px;
    }
    .topbar-link {
      padding: 8px 11px;
      border: 1px solid #d7e0db;
      border-radius: 10px;
      background: white;
      color: #245550;
      font-size: 11px;
      font-weight: 700;
      cursor: pointer;
    }
    .content {
      width: min(100%, 1500px);
      margin: auto;
      padding: 30px clamp(20px, 4vw, 55px) 55px;
    }
    .mobile-brand {
      display: none;
      font-size: 12px;
    }
    .mobile-brand .brand-mark {
      width: 28px;
      height: 28px;
      border-radius: 9px;
      font-size: 10px;
    }
    @media (max-width: 900px) {
      .shell {
        grid-template-columns: 1fr;
      }
      .sidebar {
        position: sticky;
        z-index: 5;
        height: auto;
        padding: 8px 12px;
        border-right: 0;
        border-bottom: 1px solid #e4e9e5;
      }
      .sidebar > .brand,
      .workspace,
      .nav-label,
      .sidebar-spacer,
      .profile {
        display: none;
      }
      .sidebar nav {
        display: flex;
        overflow-x: auto;
        gap: 4px;
        margin: 0;
      }
      .sidebar nav a {
        flex: 0 0 auto;
        min-height: 36px;
        padding: 7px 9px;
        font-size: 11px;
      }
      .sidebar nav a span {
        width: 16px;
      }
      .mobile-brand {
        display: inline-flex;
      }
    }
    @media (max-width: 540px) {
      .topbar {
        min-height: 58px;
        flex-wrap: wrap;
      }
      .topbar-note {
        display: none;
      }
      .content {
        padding: 20px 14px 40px;
      }
    }
  `,
})
export class AdminShellComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  get roleLabel(): string {
    return this.auth.session()?.roleCode ?? 'Workspace member';
  }

  get canManageWorkspace(): boolean {
    const roleCode = this.auth.session()?.roleCode;
    return roleCode === 'Owner' || roleCode === 'Admin';
  }

  get initials(): string {
    const userId = this.auth.session()?.userId;
    return userId ? String(userId).slice(-2).toUpperCase() : 'AH';
  }

  logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }
}
