import { ParamMap, Params } from '@angular/router';

import { GetProductsParams } from '@core/services/catalog.service';

export type SortBy = 'name' | 'price';
export type SortDirection = 'asc' | 'desc';

/** The product list's filters as they appear in the URL (?page=2&category=Camera&sortBy=price...),
 *  so a filtered list can be bookmarked, shared and survives a refresh. */
export interface ProductListQuery {
  page: number;
  category?: string;
  search?: string;
  sortBy: SortBy;
  sortDirection: SortDirection;
}

/** Reads whatever valid filters the URL carries; anything missing or invalid is left out. */
export function readQuery(params: ParamMap): Partial<ProductListQuery> {
  const query: Partial<ProductListQuery> = {};

  const page = Number(params.get('page'));
  if (page > 0) query.page = page;

  const category = params.get('category');
  if (category) query.category = category;

  const search = params.get('search');
  if (search) query.search = search;

  const sortBy = params.get('sortBy');
  if (sortBy === 'name' || sortBy === 'price') query.sortBy = sortBy;

  const sortDirection = params.get('sortDirection');
  if (sortDirection === 'asc' || sortDirection === 'desc') query.sortDirection = sortDirection;

  return query;
}

/** The URL query params for a set of filters (empty filters are dropped from the URL). */
export function toUrlParams(query: ProductListQuery): Params {
  return {
    page: query.page,
    category: query.category || null,
    search: query.search || null,
    sortBy: query.sortBy,
    sortDirection: query.sortDirection,
  };
}

/** The catalog API request for a set of filters. */
export function toApiParams(query: ProductListQuery, pageSize: number): GetProductsParams {
  return {
    pageNumber: query.page,
    pageSize,
    category: query.category,
    search: query.search,
    sortBy: query.sortBy,
    sortDirection: query.sortDirection,
  };
}
