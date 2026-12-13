import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

import { Header } from '@layout/header/header';

/** The app shell: the site header above whichever page the router shows. */
@Component({
  selector: 'app-root',
  imports: [RouterOutlet, Header],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {}
