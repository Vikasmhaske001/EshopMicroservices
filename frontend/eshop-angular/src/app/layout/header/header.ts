import { Component, computed, effect, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { debounceTime, distinctUntilChanged, filter, map } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { NotificationService } from '@core/notifications/notification.service';
import { BasketService } from '@core/services/basket.service';
import { CatalogSearchService } from '@core/services/catalog-search.service';

const SEARCH_DEBOUNCE_MS = 300;

/** The site header: brand, main nav, product search, basket and account menu. */
@Component({
  selector: 'app-header',
  imports: [RouterLink, RouterLinkActive, ReactiveFormsModule, MatIconModule, MatMenuModule],
  templateUrl: './header.html',
  styleUrl: './header.scss',
})
export class Header {
  // Services
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);
  private readonly catalogSearch = inject(CatalogSearchService);
  protected readonly authService = inject(AuthService);
  protected readonly basketService = inject(BasketService);

  // Search box
  protected readonly searchControl = new FormControl<string>('', { nonNullable: true });

  // Derived values
  protected readonly userInitial = computed(
    () => this.authService.currentUser()?.userName.charAt(0).toUpperCase() ?? ''
  );
  protected readonly isAdmin = computed(() => this.authService.roles().includes('Admin'));

  private readonly currentUrl = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects)
    ),
    { initialValue: this.router.url }
  );

  /** "Shop" covers the whole shopping flow (list, product, basket, checkout, sign-in); it only
   *  steps aside for the sections that have their own nav entry. */
  protected readonly shopActive = computed(
    () => !['/orders', '/admin', '/account'].some((prefix) => this.currentUrl().startsWith(prefix))
  );

  constructor() {
    // Typing in the box -> shared search term (debounced).
    this.searchControl.valueChanges
      .pipe(debounceTime(SEARCH_DEBOUNCE_MS), distinctUntilChanged())
      .subscribe((value) => this.applySearch(value));

    // Shared search term -> the box, for changes made elsewhere (a link with ?search=, "Clear filters").
    effect(() => {
      const term = this.catalogSearch.term();
      if (term !== this.searchControl.value.trim()) {
        this.searchControl.setValue(term, { emitEvent: false });
      }
    });
  }

  clearSearch(): void {
    this.searchControl.setValue('', { emitEvent: false });
    this.catalogSearch.clear();
  }

  logout(): void {
    this.authService.logout();
    this.notifications.info('You have been signed out.');
  }

  private applySearch(value: string): void {
    this.catalogSearch.set(value);
    // Searching from any other page goes to the product list, which shows the results.
    if (this.router.url.split('?')[0] !== '/products') {
      this.router.navigate(['/products']);
    }
  }
}
