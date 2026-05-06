import { Pipe, PipeTransform } from '@angular/core';

@Pipe({ name: 'tagLabel', standalone: true })
export class TagLabelPipe implements PipeTransform {
  transform(slug: string): string {
    if (!slug) return '';
    return slug
      .split('-')
      .map((part, i) => i === 0
        ? part.charAt(0).toUpperCase() + part.slice(1)
        : part)
      .join('-');
  }
}
