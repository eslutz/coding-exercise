import { Component } from '@angular/core';
import { AstronautDutiesComponent } from './components/astronaut-duties/astronaut-duties.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [AstronautDutiesComponent],
  templateUrl: './app.html',
  styleUrls: ['./app.scss'],
})
export class App {
  protected readonly title = 'stargate-ui';
}
