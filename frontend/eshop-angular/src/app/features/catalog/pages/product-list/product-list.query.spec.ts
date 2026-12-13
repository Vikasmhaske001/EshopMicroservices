import { convertToParamMap } from '@angular/router';

import { readQuery, toApiParams, toUrlParams } from './product-list.query';

describe('product list URL query', () => {
  it('reads valid filters from the URL', () => {
    const query = readQuery(
      convertToParamMap({ page: '2', category: 'Camera', search: 'lumix', sortBy: 'price', sortDirection: 'desc' })
    );
    expect(query).toEqual({ page: 2, category: 'Camera', search: 'lumix', sortBy: 'price', sortDirection: 'desc' });
  });

  it('ignores missing or invalid values', () => {
    expect(readQuery(convertToParamMap({ page: '-1', sortBy: 'rating', sortDirection: 'up' }))).toEqual({});
  });

  it('drops empty filters from the URL and maps filters to the API request', () => {
    const query = { page: 1, category: undefined, search: '', sortBy: 'name' as const, sortDirection: 'asc' as const };

    expect(toUrlParams(query)).toEqual({ page: 1, category: null, search: null, sortBy: 'name', sortDirection: 'asc' });
    expect(toApiParams(query, 9)).toEqual({
      pageNumber: 1,
      pageSize: 9,
      category: undefined,
      search: '',
      sortBy: 'name',
      sortDirection: 'asc',
    });
  });
});
