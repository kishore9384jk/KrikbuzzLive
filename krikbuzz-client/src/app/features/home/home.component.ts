import { Component } from '@angular/core';
import { ApiStatusComponent } from '../../shared/components/api-status/api-status.component';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [ApiStatusComponent],
  templateUrl: './home.component.html'
})
export class HomeComponent {
  readonly highlights = [
    { icon: '🏏', title: 'Live Scores', text: 'Follow every run and wicket as it happens.' },
    { icon: '🎙️', title: 'Ball-by-Ball', text: 'Detailed commentary for every delivery.' },
    { icon: '🔮', title: 'Predictions & Chat', text: 'Predict outcomes and talk cricket with fans.' },
    { icon: '🤖', title: 'AI-Powered', text: 'Smart insights that make the game easier to read.' }
  ];
}
