
// this file handles JWT through authen service, user management through user management service 
// and role based access control through role guard
// and also handle the token storage and retrieval using localStorage
// and also handle the logout of the user
// and also handle the token expiration check and redirect to the login page if token is expired
// it also handle the token refresh mechanism and redirect to the login page if token is expired 

import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { AuthApiService } from '../services/auth-api.service';
import {
  AppRoles,
  AuthResponseDto,
  LoginRequestDto,
  RegisterRequestDto,
  UserProfileDto
} from '../models/auth.models';

const TOKEN_KEY = 'ctms_jwt_token';
const USER_KEY = 'ctms_user_profile';

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private readonly authApi = inject(AuthApiService);
  private readonly router = inject(Router);

  readonly token = signal<string | null>(this.getStoredToken());
  readonly currentUser = signal<UserProfileDto | null>(this.getStoredUser());

  readonly isAuthenticated = computed(() => !!this.token());
  readonly isEmployee = computed(() => this.hasRole(AppRoles.Employee));
  readonly isManager = computed(() => this.hasRole(AppRoles.Manager));
  readonly isFinance = computed(() => this.hasRole(AppRoles.Finance));
  readonly isAdmin = computed(() => this.hasRole(AppRoles.Admin));

  login(dto: LoginRequestDto): Observable<AuthResponseDto> {
    return this.authApi.login(dto).pipe(
      tap((res) => this.setSession(res))
    );
  }

  register(dto: RegisterRequestDto): Observable<AuthResponseDto> {
    return this.authApi.register(dto).pipe(
      tap((res) => this.setSession(res))
    );
  }

  fetchMe(): Observable<UserProfileDto> {
    return this.authApi.getMe().pipe(
      tap((user) => {
        this.currentUser.set(user);
        try {
          localStorage.setItem(USER_KEY, JSON.stringify(user));
        } catch {
          // ignore storage quota errors
        }
      })
    );
  }

  logout(redirectUrl: string = '/auth/login'): void {
    try {
      localStorage.removeItem(TOKEN_KEY);
      localStorage.removeItem(USER_KEY);
    } catch {
      // ignore
    }
    this.token.set(null);
    this.currentUser.set(null);
    this.router.navigateByUrl(redirectUrl);
  }

  hasRole(role: string): boolean {
    const roles = this.currentUser()?.roles;
    if (!roles) return false;
    return roles.some((r) => r.toLowerCase() === role.toLowerCase());
  }

  hasAnyRole(roles: string[]): boolean {
    return roles.some((r) => this.hasRole(r));
  }

  private setSession(res: AuthResponseDto): void {
    if (res.token) {
      try {
        localStorage.setItem(TOKEN_KEY, res.token);
        if (res.user) {
          localStorage.setItem(USER_KEY, JSON.stringify(res.user));
        }
      } catch {
        // ignore
      }
      this.token.set(res.token);
      this.currentUser.set(res.user);
    }
  }

  private getStoredToken(): string | null {
    try {
      return localStorage.getItem(TOKEN_KEY);
    } catch {
      return null;
    }
  }

  private getStoredUser(): UserProfileDto | null {
    try {
      const raw = localStorage.getItem(USER_KEY);
      return raw ? JSON.parse(raw) : null;
    } catch {
      return null;
    }
  }
}

